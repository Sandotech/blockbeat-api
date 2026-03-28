using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Application.DTOs;
using BlockBeat.Domain.Enums;

namespace BlockBeat.Application.Services;

public class PriceAlertProcessor : IPriceAlertProcessor
{
    private static readonly TimeSpan Cooldown = TimeSpan.FromSeconds(45);

    private readonly IPriceAlertRepository _repository;
    private readonly IAlertNotificationPublisher _publisher;

    public PriceAlertProcessor(
        IPriceAlertRepository repository,
        IAlertNotificationPublisher publisher)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task ProcessAsync(
        IReadOnlyDictionary<string, CryptoAssetDto> pricesByAssetId,
        CancellationToken cancellationToken)
    {
        var alerts = await _repository.GetEnabledAsync(cancellationToken);

        foreach (var alert in alerts)
        {
            if (!pricesByAssetId.TryGetValue(alert.AssetId, out var asset) || asset.PriceUsd is null)
            {
                continue;
            }

            var price = asset.PriceUsd.Value;
            if (!MeetsThreshold(alert.Direction, price, alert.ThresholdUsd))
            {
                continue;
            }

            var now = DateTime.UtcNow;
            if (alert.LastTriggeredUtc is { } last && now - last < Cooldown)
            {
                continue;
            }

            await _repository.SetLastTriggeredAsync(alert.Id, now, cancellationToken);

            await _publisher.PublishAsync(
                new PriceAlertTriggeredNotificationDto(
                    alert.Id,
                    asset.Id,
                    asset.Symbol,
                    asset.Name,
                    price,
                    alert.ThresholdUsd,
                    alert.Direction,
                    alert.OwnerKey,
                    now),
                cancellationToken);
        }
    }

    private static bool MeetsThreshold(PriceAlertDirection direction, decimal price, decimal threshold) =>
        direction == PriceAlertDirection.Above ? price >= threshold : price <= threshold;
}
