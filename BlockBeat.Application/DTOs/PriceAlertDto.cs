using BlockBeat.Domain.Enums;

namespace BlockBeat.Application.DTOs;

public record PriceAlertDto(
    Guid Id,
    string AssetId,
    decimal ThresholdUsd,
    PriceAlertDirection Direction,
    string? OwnerKey,
    bool IsEnabled,
    DateTime CreatedUtc,
    DateTime? LastTriggeredUtc);
