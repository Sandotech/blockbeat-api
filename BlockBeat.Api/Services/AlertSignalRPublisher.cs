using BlockBeat.Application.Common;
using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Application.DTOs;
using BlockBeat.Api.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace BlockBeat.Api.Services;

public sealed class AlertSignalRPublisher : IAlertNotificationPublisher
{
    private readonly IHubContext<CryptoHub> _hubContext;
    private readonly ILogger<AlertSignalRPublisher> _logger;

    public AlertSignalRPublisher(IHubContext<CryptoHub> hubContext, ILogger<AlertSignalRPublisher> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task PublishAsync(PriceAlertTriggeredNotificationDto notification, CancellationToken cancellationToken)
    {
        var assetId = AssetIdNormalizer.Normalize(notification.AssetId);
        if (string.IsNullOrEmpty(assetId))
        {
            return;
        }

        try
        {
            await _hubContext.Clients
                .Group(HubGroupNames.Asset(assetId))
                .SendAsync("ReceiveAlert", notification, cancellationToken);

            if (!string.IsNullOrEmpty(notification.OwnerKey))
            {
                var ownerKey = AlertOwnerKeyNormalizer.Normalize(notification.OwnerKey);
                if (!string.IsNullOrEmpty(ownerKey))
                {
                    await _hubContext.Clients
                        .Group(HubGroupNames.Alerts(ownerKey))
                        .SendAsync("ReceiveAlert", notification, cancellationToken);
                }
            }

            _logger.LogInformation(
                "Alert {AlertId} fired for {AssetId} at {PriceUsd}",
                notification.AlertId,
                assetId,
                notification.PriceUsd);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to push alert {AlertId}", notification.AlertId);
        }
    }
}
