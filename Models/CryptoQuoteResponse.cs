namespace CryptoExchangeApi.Models;

/// <summary>
/// Response DTO returned to clients containing cryptocurrency quotes
/// in multiple fiat currencies.
/// </summary>
public sealed record CryptoQuoteResponse
{
    public required string CryptoCode { get; init; }
    public required decimal Usd { get; init; }
    public required decimal Eur { get; init; }
    public required decimal Brl { get; init; }
    public required decimal Gbp { get; init; }
    public required decimal Aud { get; init; }
}