namespace CryptoExchangeApi.Configuration;

/// <summary>
/// Strongly-typed settings for external API configuration.
/// Bound from appsettings.json using the Options Pattern.
/// </summary>
public sealed class ApiSettings
{
    public const string SectionName = "ApiSettings";

    public required CoinMarketCapSettings CoinMarketCap { get; init; }
    public required ExchangeRatesSettings ExchangeRates { get; init; }
}

public sealed class CoinMarketCapSettings
{
    public required string BaseUrl { get; init; }
    public required string ApiKey { get; init; }
}

public sealed class ExchangeRatesSettings
{
    public required string BaseUrl { get; init; }
    public required string AccessKey { get; init; }
}