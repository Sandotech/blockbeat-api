using System.Collections.Concurrent;
using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Domain.Entities;

namespace BlockBeat.Infrastructure.Services;

public class InMemoryPriceAlertRepository : IPriceAlertRepository
{
    private readonly ConcurrentDictionary<Guid, PriceAlert> _alerts = new();

    public Task<PriceAlert?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        _alerts.TryGetValue(id, out var alert);
        return Task.FromResult(alert);
    }

    public Task<IReadOnlyList<PriceAlert>> GetEnabledAsync(CancellationToken cancellationToken)
    {
        var list = _alerts.Values.Where(a => a.IsEnabled).ToList();
        return Task.FromResult<IReadOnlyList<PriceAlert>>(list);
    }

    public Task<IReadOnlyList<PriceAlert>> ListByOwnerKeyAsync(string ownerKey, CancellationToken cancellationToken)
    {
        var list = _alerts.Values
            .Where(a => string.Equals(a.OwnerKey, ownerKey, StringComparison.Ordinal))
            .OrderByDescending(a => a.CreatedUtc)
            .ToList();
        return Task.FromResult<IReadOnlyList<PriceAlert>>(list);
    }

    public Task AddAsync(PriceAlert alert, CancellationToken cancellationToken)
    {
        if (!_alerts.TryAdd(alert.Id, alert))
        {
            throw new InvalidOperationException("Alert id collision.");
        }

        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_alerts.TryRemove(id, out _));

    public Task SetLastTriggeredAsync(Guid id, DateTime utc, CancellationToken cancellationToken)
    {
        if (!_alerts.TryGetValue(id, out var existing))
        {
            return Task.CompletedTask;
        }

        _alerts[id] = existing with { LastTriggeredUtc = utc };
        return Task.CompletedTask;
    }

    public Task<IReadOnlyCollection<string>> GetEnabledDistinctAssetIdsAsync(CancellationToken cancellationToken)
    {
        var ids = _alerts.Values
            .Where(a => a.IsEnabled)
            .Select(a => a.AssetId)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        return Task.FromResult<IReadOnlyCollection<string>>(ids);
    }
}
