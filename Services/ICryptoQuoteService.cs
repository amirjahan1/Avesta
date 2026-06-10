using CryptoExchangeApi.Models;

namespace CryptoExchangeApi.Services;

/// <summary>
/// Abstraction for fetching cryptocurrency quotes in multiple fiat currencies.
/// </summary>
public interface ICryptoQuoteService
{
    /// <summary>
    /// Retrieves the current quote for the specified cryptocurrency code.
    /// </summary>
    /// <param name="cryptoCode">The cryptocurrency symbol (e.g., "BTC", "ETH").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A <see cref="CryptoQuoteResponse"/> with prices in USD, EUR, BRL, GBP, and AUD.</returns>
    /// <exception cref="ArgumentException">Thrown when cryptoCode is null, empty, or invalid.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the external API returns an error.</exception>
    /// <exception cref="HttpRequestException">Thrown on network or HTTP failures.</exception>
    Task<CryptoQuoteResponse> GetQuoteAsync(string cryptoCode, CancellationToken cancellationToken = default);
}