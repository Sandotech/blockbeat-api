using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Application.DTOs;
using BlockBeat.Domain.Entities;

namespace BlockBeat.Application.Services;

public class CryptoMarketService : ICryptoMarketService
{
    private readonly ICryptoMarketDataProvider _marketDataProvider;

    public CryptoMarketService(ICryptoMarketDataProvider marketDataProvider)
    {
        _marketDataProvider = marketDataProvider;
    }

    public async Task<IReadOnlyList<CryptoAssetDto>> GetDashboardAsync(CancellationToken cancellationToken)
    {
        var assets = await _marketDataProvider.GetAssetsAsync(5, 0, null, cancellationToken);
        return assets.Select(ToDto).ToList();
    }

    public async Task<CryptoAssetsPageDto> GetAssetsAsync(
        int limit,
        int offset,
        string? search,
        CancellationToken cancellationToken)
    {
        var assets = await _marketDataProvider.GetAssetsAsync(limit, offset, search, cancellationToken);
        var items = assets.Select(ToDto).ToList();
        return new CryptoAssetsPageDto(items, limit, offset, items.Count);
    }

    public async Task<CryptoAssetDto?> GetAssetByIdAsync(string id, CancellationToken cancellationToken)
    {
        var asset = await _marketDataProvider.GetAssetByIdAsync(id, cancellationToken);
        return asset is null ? null : ToDto(asset);
    }

    private static CryptoAssetDto ToDto(CryptoAsset a) =>
        new(
            a.Id,
            a.Rank,
            a.Symbol,
            a.Name,
            a.PriceUsd,
            a.ChangePercent24Hr,
            a.VolumeUsd24Hr,
            a.MarketCapUsd,
            a.Supply,
            a.MaxSupply,
            a.Vwap24Hr,
            a.Explorer,
            a.Timestamp);
}
