using System.Net.Http.Json;
using System.Text.Json;
using CryptoExchangeApi.Configuration;
using CryptoExchangeApi.Models;
using Microsoft.Extensions.Options;

namespace CryptoExchangeApi.Services;

/// <summary>
/// Orchestrates calls to CoinMarketCap and ExchangeRates APIs to produce
/// a unified cryptocurrency quote in multiple fiat currencies.
/// </summary>
public sealed class CryptoQuoteService : ICryptoQuoteService
{
    private const string Usd = "USD";

    private static readonly string[] TargetCurrencies = ["EUR", "BRL", "GBP", "AUD"];

    private readonly HttpClient _coinMarketCapClient;
    private readonly HttpClient _exchangeRatesClient;
    private readonly ILogger<CryptoQuoteService> _logger;

    public CryptoQuoteService(
        IHttpClientFactory httpClientFactory,
        ILogger<CryptoQuoteService> logger)
    {
        ArgumentNullException.ThrowIfNull(httpClientFactory);

        _coinMarketCapClient = httpClientFactory.CreateClient(HttpClientNames.CoinMarketCap);
        _exchangeRatesClient = httpClientFactory.CreateClient(HttpClientNames.ExchangeRates);
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<CryptoQuoteResponse> GetQuoteAsync(
        string cryptoCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(cryptoCode))
        {
            throw new ArgumentException("Cryptocurrency code must not be null or empty.", nameof(cryptoCode));
        }

        var upperCode = cryptoCode.Trim().ToUpperInvariant();

        _logger.LogInformation("Fetching quote for {CryptoCode}", upperCode);

        // Step 1: Fetch USD price from CoinMarketCap
        decimal usdPrice = await FetchUsdPriceAsync(upperCode, cancellationToken);

        // Step 2: Fetch exchange rates from USD to target currencies
        Dictionary<string, decimal> rates = await FetchExchangeRatesAsync(cancellationToken);

        // Step 3: Build the final response
        var response = new CryptoQuoteResponse
        {
            CryptoCode = upperCode,
            Usd = usdPrice,
            Eur = CalculateConvertedPrice(usdPrice, rates, "EUR"),
            Brl = CalculateConvertedPrice(usdPrice, rates, "BRL"),
            Gbp = CalculateConvertedPrice(usdPrice, rates, "GBP"),
            Aud = CalculateConvertedPrice(usdPrice, rates, "AUD")
        };

        _logger.LogInformation(
            "Successfully retrieved quote for {CryptoCode}: USD={Usd}, EUR={Eur}, BRL={Brl}, GBP={Gbp}, AUD={Aud}",
            upperCode, response.Usd, response.Eur, response.Brl, response.Gbp, response.Aud);

        return response;
    }

    private async Task<decimal> FetchUsdPriceAsync(
        string cryptoCode,
        CancellationToken cancellationToken)
    {
        try
        {
            var response = await _coinMarketCapClient.GetAsync(
                $"v2/cryptocurrency/quotes/latest?symbol={cryptoCode}",
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                await HandleCoinMarketCapErrorAsync(response, cryptoCode);
            }

            var result = await response.Content
                .ReadFromJsonAsync<CoinMarketCapResponse>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

            if (result?.Data is null
                || !result.Data.TryGetValue(cryptoCode, out var cryptoDataArray)
                || cryptoDataArray is null
                || cryptoDataArray.Length == 0
                || cryptoDataArray[0].Quote is null
                || !cryptoDataArray[0].Quote!.TryGetValue(Usd, out var quoteInfo)
                || quoteInfo is null)
            {
                _logger.LogError("CoinMarketCap returned an unexpected response structure for {CryptoCode}", cryptoCode);
                throw new InvalidOperationException(
                    $"No quote data available for cryptocurrency '{cryptoCode}'. The symbol may be invalid.");
            }

            return quoteInfo.Price;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (ArgumentException)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            throw;
        }
        catch (Exception ex) when (ex is TaskCanceledException or OperationCanceledException)
        {
            _logger.LogError(ex, "Request to CoinMarketCap timed out for {CryptoCode}", cryptoCode);
            throw new HttpRequestException(
                "The request to CoinMarketCap timed out. Please try again later.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error fetching USD price from CoinMarketCap for {CryptoCode}", cryptoCode);
            throw new HttpRequestException(
                "An unexpected error occurred while fetching the cryptocurrency quote.");
        }
    }

    private async Task<Dictionary<string, decimal>> FetchExchangeRatesAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var symbols = string.Join(",", TargetCurrencies);
            var response = await _exchangeRatesClient.GetAsync(
                $"latest?base=USD&symbols={symbols}",
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "ExchangeRates API returned status {StatusCode}",
                    (int)response.StatusCode);
                throw new InvalidOperationException(
                    "Unable to retrieve exchange rates at this time. Please try again later.");
            }

            var result = await response.Content
                .ReadFromJsonAsync<ExchangeRatesResponse>(
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
                    cancellationToken);

            if (result is not { Success: true, Rates: not null })
            {
                _logger.LogError("ExchangeRates API returned success=false or null rates");
                throw new InvalidOperationException(
                    "The exchange rates service returned an unsuccessful response.");
            }

            return result.Rates;
        }
        catch (InvalidOperationException)
        {
            throw;
        }
        catch (HttpRequestException)
        {
            throw;
        }
        catch (Exception ex) when (ex is TaskCanceledException or OperationCanceledException)
        {
            _logger.LogError(ex, "Request to ExchangeRates timed out");
            throw new HttpRequestException(
                "The request to the exchange rates service timed out. Please try again later.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error fetching exchange rates");
            throw new HttpRequestException(
                "An unexpected error occurred while fetching exchange rates.");
        }
    }

    private static async Task HandleCoinMarketCapErrorAsync(
        HttpResponseMessage response,
        string cryptoCode)
    {
        var statusCode = (int)response.StatusCode;

        if (statusCode == 429)
        {
            throw new InvalidOperationException(
                "CoinMarketCap API rate limit exceeded. Please try again later.");
        }

        if (statusCode == 401 || statusCode == 403)
        {
            throw new InvalidOperationException(
                "Invalid or unauthorized CoinMarketCap API key. Please check your configuration.");
        }

        if (statusCode == 400)
        {
            throw new ArgumentException(
                $"The cryptocurrency code '{cryptoCode}' is not valid or recognized.");
        }

        throw new HttpRequestException(
            $"CoinMarketCap API returned status code {statusCode}.");
    }

    private static decimal CalculateConvertedPrice(
        decimal usdPrice,
        Dictionary<string, decimal> rates,
        string currency)
    {
        if (rates.TryGetValue(currency, out var rate))
        {
            return Math.Round(usdPrice * rate, 8);
        }

        return 0m;
    }
}