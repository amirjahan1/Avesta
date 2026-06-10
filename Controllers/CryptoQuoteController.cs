using CryptoExchangeApi.Models;
using CryptoExchangeApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace CryptoExchangeApi.Controllers;

/// <summary>
/// Controller for retrieving cryptocurrency quotes in multiple fiat currencies.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class CryptoQuoteController : ControllerBase
{
    private readonly ICryptoQuoteService _cryptoQuoteService;
    private readonly ILogger<CryptoQuoteController> _logger;

    public CryptoQuoteController(
        ICryptoQuoteService cryptoQuoteService,
        ILogger<CryptoQuoteController> logger)
    {
        _cryptoQuoteService = cryptoQuoteService ?? throw new ArgumentNullException(nameof(cryptoQuoteService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Retrieves the current quote for a given cryptocurrency across USD, EUR, BRL, GBP, and AUD.
    /// </summary>
    /// <param name="cryptoCode">The cryptocurrency symbol (e.g., "BTC", "ETH").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A <see cref="CryptoQuoteResponse"/> with the current prices.</returns>
    /// <response code="200">Returns the cryptocurrency quote.</response>
    /// <response code="400">The cryptoCode parameter is missing or invalid.</response>
    /// <response code="500">An error occurred while fetching the quote.</response>
    [HttpGet("{cryptoCode}")]
    [ProducesResponseType(typeof(CryptoQuoteResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CryptoQuoteResponse>> GetQuote(
        string cryptoCode,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Received quote request for: {CryptoCode}", cryptoCode);

        try
        {
            var result = await _cryptoQuoteService.GetQuoteAsync(cryptoCode, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid request for crypto code: {CryptoCode}", cryptoCode);
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Service error while fetching quote for: {CryptoCode}", cryptoCode);
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { error = ex.Message });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Network error while fetching quote for: {CryptoCode}", cryptoCode);
            return StatusCode(
                StatusCodes.Status502BadGateway,
                new { error = ex.Message });
        }
    }
}