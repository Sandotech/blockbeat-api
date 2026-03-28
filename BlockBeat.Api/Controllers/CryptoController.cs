using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Application.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace BlockBeat.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class CryptoController : ControllerBase
{
    private const int DefaultLimit = 20;
    private const int MaxLimit = 100;
    private const int MinLimit = 1;

    private readonly ICryptoMarketService _marketService;

    public CryptoController(ICryptoMarketService marketService)
    {
        _marketService = marketService;
    }

    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(IReadOnlyList<CryptoAssetDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CryptoAssetDto>>> GetDashboard(
        CancellationToken cancellationToken)
    {
        var result = await _marketService.GetDashboardAsync(cancellationToken);
        return Ok(result);
    }

    [HttpGet("assets")]
    [ProducesResponseType(typeof(CryptoAssetsPageDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CryptoAssetsPageDto>> GetAssets(
        [FromQuery] int limit = DefaultLimit,
        [FromQuery] int offset = 0,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, MinLimit, MaxLimit);
        offset = Math.Max(0, offset);
        var result = await _marketService.GetAssetsAsync(limit, offset, search, cancellationToken);
        return Ok(result);
    }

    [HttpGet("assets/{id}")]
    [ProducesResponseType(typeof(CryptoAssetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CryptoAssetDto>> GetAssetById(
        [FromRoute] string id,
        CancellationToken cancellationToken)
    {
        var asset = await _marketService.GetAssetByIdAsync(id, cancellationToken);
        if (asset is null)
        {
            return NotFound();
        }

        return Ok(asset);
    }
}
