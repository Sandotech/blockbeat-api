using BlockBeat.Application.DTOs;

namespace BlockBeat.Application.Common.Interfaces;

public interface IPriceAlertProcessor
{
    /// <summary>
    /// Evaluates enabled alerts against latest prices and publishes notifications (with per-alert cooldown).
    /// </summary>
    Task ProcessAsync(
        IReadOnlyDictionary<string, CryptoAssetDto> pricesByAssetId,
        CancellationToken cancellationToken);
}
