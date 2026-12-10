namespace ByteBrief.Worker.scrapers;

using System.ComponentModel.DataAnnotations;
using ByteBrief.Worker.models;
using HtmlAgilityPack;
using System.Net;
using System.Xml.Linq;

public class BleepingComputerScraper
{
    private readonly HttpClient _httpClient;

    public BleepingComputerScraper(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<List<NewsArticle>> ScrapeNewArticlesAsync()
    {
        var news = new List<NewsArticle>();
        string feedUrl = "https://www.bleepingcomputer.com/feed/";

        var rssXml = await _httpClient.GetStringAsync(feedUrl);
        var xmlDoc = XDocument.Parse(rssXml);

        XNamespace contentNs = "http://purl.org/rss/1.0/modules/content/";
        var items = xmlDoc.Descendants("item");

        foreach (var item in items)
        {
            if (news.Count >= 5) break;

            var categories = item.Elements("category")
                .Select(c => c.Value.Trim().ToLower())
                .ToList();

            if (categories.Any(c => c.Contains("deals"))) continue;

            string title = WebUtility.HtmlDecode(item.Element("title")?.Value.Trim() ?? string.Empty);
            string link = item.Element("link")?.Value.Trim() ?? string.Empty;

            string rawContent = item.Element(contentNs + "encoded")?.Value
                             ?? item.Element("description")?.Value
                             ?? string.Empty;

            var htmlDoc = new HtmlDocument();
            htmlDoc.LoadHtml(rawContent);
            string textContent = WebUtility.HtmlDecode(htmlDoc.DocumentNode.InnerText).Trim();

            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(link))
                continue;

            news.Add(new NewsArticle
            {
                Id = Guid.NewGuid(),
                Title = title,
                Url = link,
                Source = "BleepingComputer",
                TextContent = textContent,
                Score = 0,
                DateFetched = DateOnly.FromDateTime(DateTime.Now),
                Status = NewsStatus.Pending
            });
        }

        return news;

    }
}

