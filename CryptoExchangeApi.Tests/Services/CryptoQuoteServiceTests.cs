using System.Net;
using System.Text.Json;
using CryptoExchangeApi.Configuration;
using CryptoExchangeApi.Models;
using CryptoExchangeApi.Services;
using Microsoft.Extensions.Logging;
using Moq;
using Moq.Protected;

namespace CryptoExchangeApi.Tests.Services;

public sealed class CryptoQuoteServiceTests
{
    private readonly Mock<ILogger<CryptoQuoteService>> _loggerMock;
    private readonly Mock<IHttpClientFactory> _httpClientFactoryMock;

    public CryptoQuoteServiceTests()
    {
        _loggerMock = new Mock<ILogger<CryptoQuoteService>>();
        _httpClientFactoryMock = new Mock<IHttpClientFactory>();
    }

    // ---------------------------------------------------------------
    // Constructor tests
    // ---------------------------------------------------------------

    [Fact]
    public void Constructor_WithNullHttpClientFactory_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => new CryptoQuoteService(null!, _loggerMock.Object));

        Assert.Equal("httpClientFactory", exception.ParamName);
    }

    [Fact]
    public void Constructor_WithNullLogger_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(
            () => new CryptoQuoteService(_httpClientFactoryMock.Object, null!));

        Assert.Equal("logger", exception.ParamName);
    }

    // ---------------------------------------------------------------
    // Input validation
    // ---------------------------------------------------------------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetQuoteAsync_WithNullOrWhitespaceCryptoCode_ThrowsArgumentException(string? cryptoCode)
    {
        var sut = CreateService();

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => sut.GetQuoteAsync(cryptoCode!));

        Assert.Equal("cryptoCode", exception.ParamName);
    }

    // ---------------------------------------------------------------
    // Happy path
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetQuoteAsync_WithValidCryptoCode_ReturnsCorrectQuote()
    {
        // Arrange
        var cryptoCode = "BTC";
        var usdPrice = 67500.50m;

        var exchangeRates = new Dictionary<string, decimal>
        {
            { "EUR", 0.92m },
            { "BRL", 5.10m },
            { "GBP", 0.79m },
            { "AUD", 1.52m }
        };

        var sut = CreateService(
            coinMarketCapResponseCode: HttpStatusCode.OK,
            coinMarketCapResponseBody: CreateCoinMarketCapJson(cryptoCode, usdPrice),
            exchangeRatesResponseCode: HttpStatusCode.OK,
            exchangeRatesResponseBody: CreateExchangeRatesJson(exchangeRates));

        // Act
        var result = await sut.GetQuoteAsync(cryptoCode);

        // Assert
        Assert.Equal("BTC", result.CryptoCode);
        Assert.Equal(usdPrice, result.Usd);
        Assert.Equal(usdPrice * 0.92m, result.Eur);
        Assert.Equal(usdPrice * 5.10m, result.Brl);
        Assert.Equal(usdPrice * 0.79m, result.Gbp);
        Assert.Equal(usdPrice * 1.52m, result.Aud);
    }

    [Fact]
    public async Task GetQuoteAsync_WithLowerCaseCryptoCode_NormalizesToUpper()
    {
        // Arrange
        var usdPrice = 3000m;
        var exchangeRates = new Dictionary<string, decimal>
        {
            { "EUR", 0.92m },
            { "BRL", 5.10m },
            { "GBP", 0.79m },
            { "AUD", 1.52m }
        };

        var sut = CreateService(
            coinMarketCapResponseCode: HttpStatusCode.OK,
            coinMarketCapResponseBody: CreateCoinMarketCapJson("ETH", usdPrice),
            exchangeRatesResponseCode: HttpStatusCode.OK,
            exchangeRatesResponseBody: CreateExchangeRatesJson(exchangeRates));

        // Act
        var result = await sut.GetQuoteAsync("eth");

        // Assert
        Assert.Equal("ETH", result.CryptoCode);
    }

    // ---------------------------------------------------------------
    // CoinMarketCap error scenarios
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetQuoteAsync_WhenCoinMarketCapReturns401_ThrowsInvalidOperationException()
    {
        var sut = CreateService(coinMarketCapResponseCode: HttpStatusCode.Unauthorized);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.GetQuoteAsync("BTC"));

        Assert.Contains("API key", exception.Message);
    }

    [Fact]
    public async Task GetQuoteAsync_WhenCoinMarketCapReturns429_ThrowsInvalidOperationException()
    {
        var sut = CreateService(coinMarketCapResponseCode: HttpStatusCode.TooManyRequests);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.GetQuoteAsync("BTC"));

        Assert.Contains("rate limit", exception.Message);
    }

    [Fact]
    public async Task GetQuoteAsync_WhenCoinMarketCapReturns400_ThrowsArgumentException()
    {
        var sut = CreateService(coinMarketCapResponseCode: HttpStatusCode.BadRequest);

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => sut.GetQuoteAsync("INVALID"));

        Assert.Contains("INVALID", exception.Message);
    }

    [Fact]
    public async Task GetQuoteAsync_WhenCoinMarketCapReturns500_ThrowsHttpRequestException()
    {
        var sut = CreateService(coinMarketCapResponseCode: HttpStatusCode.InternalServerError);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => sut.GetQuoteAsync("BTC"));
    }

    // ---------------------------------------------------------------
    // ExchangeRates error scenarios
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetQuoteAsync_WhenExchangeRatesReturns500_ThrowsInvalidOperationException()
    {
        // Arrange
        var usdPrice = 50000m;
        var sut = CreateService(
            coinMarketCapResponseCode: HttpStatusCode.OK,
            coinMarketCapResponseBody: CreateCoinMarketCapJson("BTC", usdPrice),
            exchangeRatesResponseCode: HttpStatusCode.InternalServerError);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.GetQuoteAsync("BTC"));
    }

    [Fact]
    public async Task GetQuoteAsync_WhenExchangeRatesReturnsSuccessFalse_ThrowsInvalidOperationException()
    {
        // Arrange
        var usdPrice = 50000m;
        var sut = CreateService(
            coinMarketCapResponseCode: HttpStatusCode.OK,
            coinMarketCapResponseBody: CreateCoinMarketCapJson("BTC", usdPrice),
            exchangeRatesResponseCode: HttpStatusCode.OK,
            exchangeRatesResponseBody: """{"success":false,"rates":null}""");

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.GetQuoteAsync("BTC"));
    }

    // ---------------------------------------------------------------
    // Data parsing edge cases
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetQuoteAsync_WhenCoinMarketCapDataIsNull_ThrowsInvalidOperationException()
    {
        var sut = CreateService(
            coinMarketCapResponseCode: HttpStatusCode.OK,
            coinMarketCapResponseBody: """{"data":null}""");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.GetQuoteAsync("BTC"));

        Assert.Contains("No quote data available", exception.Message);
    }

    [Fact]
    public async Task GetQuoteAsync_WhenCryptoCodeNotInResponse_ThrowsInvalidOperationException()
    {
        var usdPrice = 50000m;
        var sut = CreateService(
            coinMarketCapResponseCode: HttpStatusCode.OK,
            coinMarketCapResponseBody: CreateCoinMarketCapJson("ETH", usdPrice));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sut.GetQuoteAsync("BTC"));

        Assert.Contains("No quote data available", exception.Message);
    }

    // ---------------------------------------------------------------
    // Timeout / Cancellation
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetQuoteAsync_WhenCancellationTokenIsCancelled_ThrowsHttpRequestException()
    {
        // Arrange
        var usdPrice = 50000m;
        using var cts = new CancellationTokenSource();

        var sut = CreateService(
            coinMarketCapResponseCode: HttpStatusCode.OK,
            coinMarketCapResponseBody: CreateCoinMarketCapJson("BTC", usdPrice),
            exchangeRatesResponseCode: HttpStatusCode.OK,
            exchangeRatesResponseBody: CreateExchangeRatesJson(new Dictionary<string, decimal>
            {
                { "EUR", 0.92m },
                { "BRL", 5.10m },
                { "GBP", 0.79m },
                { "AUD", 1.52m }
            }),
            delayMs: 5000); // Long delay to ensure cancellation fires first

        // Act
        cts.CancelAfter(50);
        var task = sut.GetQuoteAsync("BTC", cts.Token);

        // Assert
        await Assert.ThrowsAsync<HttpRequestException>(() => task);
    }

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------

    private CryptoQuoteService CreateService(
        HttpStatusCode coinMarketCapResponseCode = HttpStatusCode.OK,
        string? coinMarketCapResponseBody = null,
        HttpStatusCode exchangeRatesResponseCode = HttpStatusCode.OK,
        string? exchangeRatesResponseBody = null,
        int delayMs = 0)
    {
        var coinMarketCapHandler = CreateHandler(coinMarketCapResponseCode, coinMarketCapResponseBody, delayMs);
        var exchangeRatesHandler = CreateHandler(exchangeRatesResponseCode, exchangeRatesResponseBody, delayMs);

        var coinMarketCapClient = new HttpClient(coinMarketCapHandler.Object)
        {
            BaseAddress = new Uri("https://pro-api.coinmarketcap.com/")
        };

        var exchangeRatesClient = new HttpClient(exchangeRatesHandler.Object)
        {
            BaseAddress = new Uri("http://api.exchangeratesapi.io/v1/")
        };

        _httpClientFactoryMock
            .Setup(f => f.CreateClient(HttpClientNames.CoinMarketCap))
            .Returns(coinMarketCapClient);

        _httpClientFactoryMock
            .Setup(f => f.CreateClient(HttpClientNames.ExchangeRates))
            .Returns(exchangeRatesClient);

        return new CryptoQuoteService(_httpClientFactoryMock.Object, _loggerMock.Object);
    }

    private static Mock<HttpMessageHandler> CreateHandler(
        HttpStatusCode statusCode,
        string? responseBody,
        int delayMs)
    {
        var handler = new Mock<HttpMessageHandler>();

        handler
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .Returns((HttpRequestMessage _, CancellationToken __) =>
            {
                if (delayMs > 0)
                {
                    Task.Delay(delayMs).Wait();
                }

                return Task.FromResult(new HttpResponseMessage
                {
                    StatusCode = statusCode,
                    Content = new StringContent(responseBody ?? string.Empty)
                });
            });

        return handler;
    }

    private static string CreateCoinMarketCapJson(string cryptoCode, decimal usdPrice)
    {
        return JsonSerializer.Serialize(new CoinMarketCapResponse
        {
            Data = new Dictionary<string, CryptoData[]>
            {
                {
                    cryptoCode,
                    new[]
                    {
                        new CryptoData
                        {
                            Quote = new Dictionary<string, QuoteInfo>
                            {
                                {
                                    "USD",
                                    new QuoteInfo { Price = usdPrice }
                                }
                            }
                        }
                    }
                }
            }
        });
    }

    private static string CreateExchangeRatesJson(Dictionary<string, decimal> rates)
    {
        return JsonSerializer.Serialize(new ExchangeRatesResponse
        {
            Success = true,
            Rates = rates
        });
    }
}