using BlockBeat.Domain.Entities;

namespace BlockBeat.Application.Common.Interfaces;

public interface ICryptoMarketDataProvider
{
    Task<IReadOnlyList<CryptoAsset>> GetAssetsAsync(
        int limit,
        int offset,
        string? search,
        CancellationToken cancellationToken);

    Task<CryptoAsset?> GetAssetByIdAsync(string id, CancellationToken cancellationToken);
}
