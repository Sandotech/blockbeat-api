namespace BlockBeat.Application.Common.Interfaces;

/// <summary>
/// Tracks which CoinCap asset ids at least one connection is subscribed to (for targeted polling and group fan-out).
/// </summary>
public interface IAssetGroupSubscriptionTracker
{
    void RegisterAssetSubscription(string connectionId, string normalizedAssetId);

    void UnregisterAssetSubscription(string connectionId, string normalizedAssetId);

    void RemoveConnection(string connectionId);

    IReadOnlyCollection<string> GetSubscribedAssetIds();
}
