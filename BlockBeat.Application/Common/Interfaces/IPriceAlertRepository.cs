using BlockBeat.Domain.Entities;

namespace BlockBeat.Application.Common.Interfaces;

public interface IPriceAlertRepository
{
    Task<PriceAlert?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PriceAlert>> GetEnabledAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<PriceAlert>> ListByOwnerKeyAsync(string ownerKey, CancellationToken cancellationToken);

    Task AddAsync(PriceAlert alert, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);

    Task SetLastTriggeredAsync(Guid id, DateTime utc, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<string>> GetEnabledDistinctAssetIdsAsync(CancellationToken cancellationToken);
}
