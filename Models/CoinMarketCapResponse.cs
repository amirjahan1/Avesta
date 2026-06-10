using System.Text.Json.Serialization;

namespace CryptoExchangeApi.Models;

/// <summary>
/// Represents the response from CoinMarketCap's /v2/cryptocurrency/quotes/latest endpoint.
/// </summary>
public sealed record CoinMarketCapResponse
{
    [JsonPropertyName("data")]
    public Dictionary<string, CryptoData[]>? Data { get; init; }
}

public sealed record CryptoData
{
    [JsonPropertyName("quote")]
    public Dictionary<string, QuoteInfo>? Quote { get; init; }
}

public sealed record QuoteInfo
{
    [JsonPropertyName("price")]
    public decimal Price { get; init; }
}