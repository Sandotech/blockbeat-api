using BlockBeat.Domain.Enums;

namespace BlockBeat.Application.DTOs;

/// <summary>
/// Payload for SignalR method <c>ReceiveAlert</c>.
/// </summary>
public record PriceAlertTriggeredNotificationDto(
    Guid AlertId,
    string AssetId,
    string Symbol,
    string Name,
    decimal PriceUsd,
    decimal ThresholdUsd,
    PriceAlertDirection Direction,
    string? OwnerKey,
    DateTime TriggeredAtUtc);
