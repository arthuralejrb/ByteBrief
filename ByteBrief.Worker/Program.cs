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
        throw new InvalidOperationException("Chave 'Gemini:apiKey' não encontrada na configuração.");

    return new GeminiIntegration(apiKey);
    
});

var host = builder.Build();
host.Run();