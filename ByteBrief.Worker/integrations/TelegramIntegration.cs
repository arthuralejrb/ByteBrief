using System.Net;
using System.Net.Http.Json;
using ByteBrief.Worker.models;

namespace ByteBrief.Worker.integrations;

public class TelegramIntegration
{
    private readonly HttpClient _httpClient;
    private readonly string chatID;
    public TelegramIntegration(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        chatID = config["Telegram:ChatID"] ?? "";

    }

    
    async public Task SendMessageAsync(List<NewsArticle> articles, CancellationToken cancellationToken)
    {
        var body = new
        {
            chat_id = chatID,
            text = buildMessage(articles),
            parse_mode = "HTML",
            link_preview_options = new { is_disabled = true }

        };

        var response = await _httpClient.PostAsJsonAsync("sendMessage", body);
        response.EnsureSuccessStatusCode();

        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException($"Telegram API error ({response.StatusCode}): {error}");
        }

    }


    public string buildMessage(List<NewsArticle> articles)
    {
        string message = "<b>ByteBrief -- Summary of the day!</b>\n\n";

        foreach(var article in articles.OrderByDescending(a => a.Score)) {
            var title = WebUtility.HtmlEncode(article.Title);
            var summary = WebUtility.HtmlEncode(article.Summary);

            message += $"{article.DateFetched} -- <b>{title}</b>\n{summary}\n";
            message += $"Check the full article in: {article.Url}\n\n";
        
        }

        return message;
    }

}