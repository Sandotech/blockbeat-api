using BlockBeat.Domain.Enums;

namespace BlockBeat.Domain.Entities;

public record PriceAlert(
    Guid Id,
    string AssetId,
    decimal ThresholdUsd,
    PriceAlertDirection Direction,
    string? OwnerKey,
    bool IsEnabled,
    DateTime CreatedUtc,
    DateTime? LastTriggeredUtc);
