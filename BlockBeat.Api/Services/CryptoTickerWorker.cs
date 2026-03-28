using BlockBeat.Application.Common;
using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Application.DTOs;
using BlockBeat.Api.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace BlockBeat.Api.Services;

public class CryptoTickerWorker : BackgroundService
{
    private readonly IHubContext<CryptoHub> _hubContext;
    private readonly ICryptoMarketService _marketService;
    private readonly IAssetGroupSubscriptionTracker _assetSubscriptions;
    private readonly IPriceAlertRepository _alertRepository;
    private readonly IPriceAlertProcessor _alertProcessor;
    private readonly ILogger<CryptoTickerWorker> _logger;

    public CryptoTickerWorker(
        IHubContext<CryptoHub> hubContext,
        ICryptoMarketService marketService,
        IAssetGroupSubscriptionTracker assetSubscriptions,
        IPriceAlertRepository alertRepository,
        IPriceAlertProcessor alertProcessor,
        ILogger<CryptoTickerWorker> logger)
    {
        _hubContext = hubContext;
        _marketService = marketService;
        _assetSubscriptions = assetSubscriptions;
        _alertRepository = alertRepository;
        _alertProcessor = alertProcessor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("CryptoTickerWorker is starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var dashboard = await _marketService.GetDashboardAsync(stoppingToken);
                await _hubContext.Clients.All.SendAsync("ReceivePrices", dashboard, stoppingToken);
                _logger.LogInformation(
                    "Broadcasted {Count} dashboard assets. Top: {Top}",
                    dashboard.Count,
                    dashboard.FirstOrDefault()?.Symbol);

                var pricesById = new Dictionary<string, CryptoAssetDto>(StringComparer.OrdinalIgnoreCase);
                foreach (var dto in dashboard)
                {
                    pricesById[dto.Id] = dto;
                }

                var dashboardIds = new HashSet<string>(
                    dashboard.Select(d => d.Id),
                    StringComparer.OrdinalIgnoreCase);

                var extraIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var id in _assetSubscriptions.GetSubscribedAssetIds())
                {
                    extraIds.Add(id);
                }

                foreach (var id in await _alertRepository.GetEnabledDistinctAssetIdsAsync(stoppingToken))
                {
                    var normalized = AssetIdNormalizer.Normalize(id);
                    if (!string.IsNullOrEmpty(normalized))
                    {
                        extraIds.Add(normalized);
                    }
                }

                foreach (var id in extraIds)
                {
                    if (dashboardIds.Contains(id))
                    {
                        continue;
                    }

                    var asset = await _marketService.GetAssetByIdAsync(id, stoppingToken);
                    if (asset is not null)
                    {
                        pricesById[asset.Id] = asset;
                    }
                }

                foreach (var assetId in _assetSubscriptions.GetSubscribedAssetIds())
                {
                    if (!pricesById.TryGetValue(assetId, out var asset))
                    {
                        continue;
                    }

                    var groupId = AssetIdNormalizer.Normalize(asset.Id) ?? asset.Id.ToLowerInvariant();
                    await _hubContext.Clients
                        .Group(HubGroupNames.Asset(groupId))
                        .SendAsync("ReceiveAssetUpdate", asset, stoppingToken);
                }

                await _alertProcessor.ProcessAsync(pricesById, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in ticker loop");
            }

            await Task.Delay(2000, stoppingToken);
        }
    }
}
