using System.Collections.Concurrent;
using BlockBeat.Application.Common.Interfaces;

namespace BlockBeat.Api.Services;

public sealed class AssetGroupSubscriptionTracker : IAssetGroupSubscriptionTracker
{
    private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> _byConnection = new();
    private readonly ConcurrentDictionary<string, int> _refCounts = new(StringComparer.OrdinalIgnoreCase);

    public void RegisterAssetSubscription(string connectionId, string normalizedAssetId)
    {
        if (string.IsNullOrEmpty(connectionId) || string.IsNullOrEmpty(normalizedAssetId))
        {
            return;
        }

        var set = _byConnection.GetOrAdd(connectionId, _ => new ConcurrentDictionary<string, byte>());
        if (set.TryAdd(normalizedAssetId, 0))
        {
            _refCounts.AddOrUpdate(normalizedAssetId, 1, (_, c) => c + 1);
        }
    }

    public void UnregisterAssetSubscription(string connectionId, string normalizedAssetId)
    {
        if (string.IsNullOrEmpty(connectionId) || string.IsNullOrEmpty(normalizedAssetId))
        {
            return;
        }

        if (!_byConnection.TryGetValue(connectionId, out var set) ||
            !set.TryRemove(normalizedAssetId, out _))
        {
            return;
        }

        _refCounts.AddOrUpdate(
            normalizedAssetId,
            0,
            (_, c) => Math.Max(0, c - 1));

        PruneZeroRef(normalizedAssetId);

        if (set.IsEmpty)
        {
            _byConnection.TryRemove(connectionId, out _);
        }
    }

    public void RemoveConnection(string connectionId)
    {
        if (string.IsNullOrEmpty(connectionId))
        {
            return;
        }

        if (!_byConnection.TryRemove(connectionId, out var set))
        {
            return;
        }

        foreach (var assetId in set.Keys)
        {
            _refCounts.AddOrUpdate(assetId, 0, (_, c) => Math.Max(0, c - 1));
            PruneZeroRef(assetId);
        }
    }

    public IReadOnlyCollection<string> GetSubscribedAssetIds() =>
        _refCounts.Where(p => p.Value > 0).Select(p => p.Key).ToArray();

    private void PruneZeroRef(string normalizedAssetId)
    {
        if (_refCounts.TryGetValue(normalizedAssetId, out var c) && c == 0)
        {
            _refCounts.TryRemove(normalizedAssetId, out _);
        }
    }
}
