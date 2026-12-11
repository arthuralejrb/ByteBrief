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

    public Worker(
        BleepingComputerScraper scraper, 
        ILogger<Worker> logger,
        IDbContextFactory<ByteBriefContext> dbContextFactory, 
        GeminiIntegration gemini)
    {
        _gemini = gemini;
        _scraper = scraper;
        _logger = logger;
        _dbContextFactory = dbContextFactory;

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

                    await context.NewsArticles.AddRangeAsync(newsArticles);
                    await context.SaveChangesAsync();
                    _logger.LogInformation($"{newsArticles.Count} new articles saved!");
                
                }   
                
            }catch(Exception err)
            {
                _logger.LogError(err, "Error during worker cycle");
            }
            
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}
