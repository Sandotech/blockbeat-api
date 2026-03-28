using BlockBeat.Application.DTOs;

namespace BlockBeat.Application.Common.Interfaces;

public interface ICryptoMarketService
{
    Task<IReadOnlyList<CryptoAssetDto>> GetDashboardAsync(CancellationToken cancellationToken);

    Task<CryptoAssetsPageDto> GetAssetsAsync(
        int limit,
        int offset,
        string? search,
        CancellationToken cancellationToken);

    Task<CryptoAssetDto?> GetAssetByIdAsync(string id, CancellationToken cancellationToken);
}
