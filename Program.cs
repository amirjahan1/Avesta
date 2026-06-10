using CryptoExchangeApi.Configuration;
using CryptoExchangeApi.Services;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------
// 1. Configuration (Options Pattern)
// ---------------------------------------------------------------
builder.Services
    .AddOptions<ApiSettings>()
    .Bind(builder.Configuration.GetSection(ApiSettings.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

var apiSettings = builder.Configuration
    .GetSection(ApiSettings.SectionName)
    .Get<ApiSettings>();

if (apiSettings is null)
{
    throw new InvalidOperationException(
        $"Required configuration section '{ApiSettings.SectionName}' is missing or invalid.");
}

// ---------------------------------------------------------------
// 2. HttpClientFactory - Resilient and pre-configured clients
// ---------------------------------------------------------------
builder.Services.AddHttpClient(HttpClientNames.CoinMarketCap, client =>
{
    client.BaseAddress = new Uri(apiSettings.CoinMarketCap.BaseUrl);
    client.DefaultRequestHeaders.Add("X-CMC_PRO_API_KEY", apiSettings.CoinMarketCap.ApiKey);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.Timeout = TimeSpan.FromSeconds(15);
});

builder.Services.AddHttpClient(HttpClientNames.ExchangeRates, client =>
{
    client.BaseAddress = new Uri(apiSettings.ExchangeRates.BaseUrl);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.Timeout = TimeSpan.FromSeconds(15);
});

// ---------------------------------------------------------------
// 3. Application Services
// ---------------------------------------------------------------
builder.Services.AddScoped<ICryptoQuoteService, CryptoQuoteService>();

// ---------------------------------------------------------------
// 4. Controllers & Routing
// ---------------------------------------------------------------
builder.Services.AddControllers();

var app = builder.Build();

// ---------------------------------------------------------------
// 5. Middleware Pipeline
// ---------------------------------------------------------------
app.UseHttpsRedirection();
app.MapControllers();

app.Run();