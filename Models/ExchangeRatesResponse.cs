using System.Text.Json.Serialization;

namespace CryptoExchangeApi.Models;

/// <summary>
/// Represents the response from exchangeratesapi.io /latest endpoint.
/// </summary>
public sealed record ExchangeRatesResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; init; }

    [JsonPropertyName("rates")]
    public Dictionary<string, decimal>? Rates { get; init; }
}