using ByteBrief.Worker.data;
using ByteBrief.Worker.integrations;
using ByteBrief.Worker.models;
using ByteBrief.Worker.scrapers;
using Microsoft.EntityFrameworkCore;

namespace ByteBrief.Worker;

public class Worker : BackgroundService
{
    private readonly BleepingComputerScraper _scraper;
    private readonly ILogger<Worker> _logger;
    private readonly IDbContextFactory<ByteBriefContext> _dbContextFactory;
    private readonly GeminiIntegration _gemini;
    private readonly TelegramIntegration _telegram;


    public Worker(
        BleepingComputerScraper scraper, 
        ILogger<Worker> logger,
        IDbContextFactory<ByteBriefContext> dbContextFactory, 
        GeminiIntegration gemini,
        TelegramIntegration telegram)
    {
        _gemini = gemini;
        _scraper = scraper;
        _logger = logger;
        _dbContextFactory = dbContextFactory;
        _telegram = telegram;

    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {

        while (!stoppingToken.IsCancellationRequested)
        {
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
            }
            try
            {
                // scrapping for the news articles
                var bleepingComputerArticles = await _scraper.ScrapeNewArticlesAsync();
                _logger.LogInformation("Bleeping computer scrapped: {newsCount} articles at: {time}", bleepingComputerArticles.Count(), DateTimeOffset.Now);
                
                using var context =  await _dbContextFactory.CreateDbContextAsync(stoppingToken);
                
                var scrapedUrls = bleepingComputerArticles.
                Select(a => a.Url)
                .ToList();

                var existingUrls = await context.NewsArticles.
                Where(a => scrapedUrls.Contains(a.Url))
                .Select(a => a.Url)
                .ToListAsync(stoppingToken);

                var newsArticles = new List<NewsArticle>();
                foreach(var article in bleepingComputerArticles)
                {
                    if(!existingUrls.Contains(article.Url))
                    {
                        newsArticles.Add(article);
                    }

                }

                if(newsArticles.Count == 0)
                {
                    _logger.LogInformation("No recent news!");
                
                }else
                {
                    await _gemini.enrichArticleWithAIAsynch(newsArticles);
                   
                    foreach(var article in newsArticles)
                    {
                        Console.WriteLine("Article: "+ article.Title + "\nSummary: " + article.Summary + "\n" + "Score: " + article.Score + "\n");
                    
                    }

                    //saving the articles in the database
                    await context.NewsArticles.AddRangeAsync(newsArticles);
                    await context.SaveChangesAsync();
                
                    _logger.LogInformation($"{newsArticles.Count} new articles saved!");
                
                }   


                var articlesMessage = await context.NewsArticles.
                Where(a => a.Status == NewsStatus.Summarized).
                ToListAsync();

                if(articlesMessage.Count == 0)
                {
                    _logger.LogInformation("No summarized articles to send!");    

                }else
                {
                    await _telegram.SendMessageAsync(articlesMessage, stoppingToken);
                    _logger.LogInformation("Telegram message sent!");

                    foreach(var article in articlesMessage)
                    {
                        article.Status = NewsStatus.Sent;
                        article.DateSent = DateOnly.FromDateTime(DateTime.Now);

                    }

                    await context.SaveChangesAsync();
                    
                }


            }catch(Exception err)
            {
                _logger.LogError(err, "Error during worker cycle");
            }
            
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}
