using BlockBeat.Application.Common;
using BlockBeat.Application.Common.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace BlockBeat.Api.Hubs;

public sealed class CryptoHub : Hub
{
    private readonly IAssetGroupSubscriptionTracker _assetSubscriptions;
    private readonly ILogger<CryptoHub> _logger;

    public CryptoHub(
        IAssetGroupSubscriptionTracker assetSubscriptions,
        ILogger<CryptoHub> logger)
    {
        _assetSubscriptions = assetSubscriptions;
        _logger = logger;
    }

    public async Task SubscribeToAsset(string assetId)
    {
        var id = AssetIdNormalizer.Normalize(assetId);
        if (string.IsNullOrEmpty(id))
        {
            throw new HubException("Invalid asset id.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroupNames.Asset(id));
        _assetSubscriptions.RegisterAssetSubscription(Context.ConnectionId, id);
        _logger.LogDebug("Connection {ConnectionId} subscribed to asset {AssetId}", Context.ConnectionId, id);
    }

    public async Task UnsubscribeFromAsset(string assetId)
    {
        var id = AssetIdNormalizer.Normalize(assetId);
        if (string.IsNullOrEmpty(id))
        {
            return;
        }

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubGroupNames.Asset(id));
        _assetSubscriptions.UnregisterAssetSubscription(Context.ConnectionId, id);
    }

    /// <summary>
    /// Join a group that receives <c>ReceiveAlert</c> for a given owner key (same key as REST <c>ownerKey</c>).
    /// </summary>
    public async Task SubscribeToAlerts(string ownerKey)
    {
        var key = AlertOwnerKeyNormalizer.Normalize(ownerKey)
            ?? throw new HubException("Invalid owner key.");

        await Groups.AddToGroupAsync(Context.ConnectionId, HubGroupNames.Alerts(key));
        _logger.LogDebug("Connection {ConnectionId} subscribed to alerts for owner", Context.ConnectionId);
    }

    public async Task UnsubscribeFromAlerts(string ownerKey)
    {
        var key = AlertOwnerKeyNormalizer.Normalize(ownerKey);
        if (string.IsNullOrEmpty(key))
        {
            return;
        }

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, HubGroupNames.Alerts(key));
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _assetSubscriptions.RemoveConnection(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }
}
