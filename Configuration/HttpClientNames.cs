namespace CryptoExchangeApi.Configuration;

/// <summary>
/// Centralized named HttpClient identifiers used with IHttpClientFactory.
/// </summary>
public static class HttpClientNames
{
    public const string CoinMarketCap = "CoinMarketCap";
    public const string ExchangeRates = "ExchangeRates";
}