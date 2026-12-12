using ByteBrief.Worker;
using ByteBrief.Worker.data;
using ByteBrief.Worker.scrapers;
using ByteBrief.Worker.integrations;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddHttpClient<BleepingComputerScraper>();

builder.Services.AddDbContextFactory<ByteBriefContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddHostedService<Worker>();

builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var apiKey = config["Gemini:apiKey"];

    if (string.IsNullOrWhiteSpace(apiKey))
        throw new InvalidOperationException("key 'Gemini:apiKey' not found in configuration.");

    return new GeminiIntegration(apiKey);
    
});

builder.Services.AddHttpClient<TelegramIntegration>((sp, client) =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var botToken = config["Telegram:token"];

    if(string.IsNullOrEmpty(botToken))
        throw new InvalidOperationException("Token 'Telegram:token' not found in configuration");
        
    client.BaseAddress = new Uri($"https://api.telegram.org/bot{botToken}/");
});

var host = builder.Build();
host.Run();