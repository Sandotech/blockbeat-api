using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Application.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace BlockBeat.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public class AlertsController : ControllerBase
{
    private readonly IPriceAlertService _alertService;

    public AlertsController(IPriceAlertService alertService)
    {
        _alertService = alertService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(PriceAlertDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PriceAlertDto>> Create(
        [FromBody] CreatePriceAlertRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var created = await _alertService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PriceAlertDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PriceAlertDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var alert = await _alertService.GetAsync(id, cancellationToken);
        if (alert is null)
        {
            return NotFound();
        }

        return Ok(alert);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<PriceAlertDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<PriceAlertDto>>> List(
        [FromQuery] string ownerKey,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ownerKey))
        {
            return BadRequest(new { error = "Query parameter ownerKey is required." });
        }

        try
        {
            var list = await _alertService.ListByOwnerKeyAsync(ownerKey, cancellationToken);
            return Ok(list);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var removed = await _alertService.DeleteAsync(id, cancellationToken);
        if (!removed)
        {
            return NotFound();
        }

        return NoContent();
    }
}
