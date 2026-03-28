using System.Globalization;
using System.Text.Json;
using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace BlockBeat.Infrastructure.Services;

public class CoinCapMarketDataProvider : ICryptoMarketDataProvider
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<CoinCapMarketDataProvider> _logger;
    private readonly Random _random = new();

    public CoinCapMarketDataProvider(
        IHttpClientFactory httpClientFactory,
        ILogger<CoinCapMarketDataProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CryptoAsset>> GetAssetsAsync(
        int limit,
        int offset,
        string? search,
        CancellationToken cancellationToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("CoinCap");
            var query = $"assets?limit={limit}&offset={offset}";
            if (!string.IsNullOrWhiteSpace(search))
            {
                query += $"&search={Uri.EscapeDataString(search.Trim())}";
            }

            var response = await client.GetAsync(query, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("CoinCap assets returned {StatusCode}", response.StatusCode);
            }
            else
            {
                var json = await response.Content.ReadAsStringAsync(cancellationToken);
                using var doc = JsonDocument.Parse(json);
                if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
                {
                    _logger.LogWarning("CoinCap assets response missing data array");
                }
                else
                {
                    var list = new List<CryptoAsset>();
                    var ts = DateTime.UtcNow;
                    foreach (var item in data.EnumerateArray())
                    {
                        var mapped = MapAsset(item, ts);
                        if (mapped is not null)
                        {
                            list.Add(mapped);
                        }
                    }

                    if (list.Count > 0)
                    {
                        return list;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "CoinCap assets request failed; using mock data");
        }

        return GetMockAssets(Math.Clamp(limit, 1, 100));
    }

    public async Task<CryptoAsset?> GetAssetByIdAsync(string id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        var normalized = id.Trim().ToLowerInvariant();

        try
        {
            var client = _httpClientFactory.CreateClient("CoinCap");
            var response = await client.GetAsync($"assets/{Uri.EscapeDataString(normalized)}", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "CoinCap asset {Id} returned {StatusCode}",
                    normalized,
                    response.StatusCode);
                return null;
            }

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("data", out var data))
            {
                return null;
            }

            return MapAsset(data, DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "CoinCap asset {Id} request failed", normalized);
            return null;
        }
    }

    private static CryptoAsset? MapAsset(JsonElement item, DateTime timestamp)
    {
        var id = item.GetProperty("id").GetString();
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        var rank = 0;
        if (item.TryGetProperty("rank", out var rankEl))
        {
            var rankStr = rankEl.GetString();
            if (!string.IsNullOrEmpty(rankStr))
            {
                int.TryParse(rankStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out rank);
            }
        }

        var symbol = item.GetProperty("symbol").GetString() ?? "?";
        var name = item.TryGetProperty("name", out var nameEl) ? nameEl.GetString() ?? symbol : symbol;

        return new CryptoAsset(
            id,
            rank,
            symbol,
            name,
            ParseDecimalOptional(item, "priceUsd"),
            ParseDecimalOptional(item, "changePercent24Hr"),
            ParseDecimalOptional(item, "volumeUsd24Hr"),
            ParseDecimalOptional(item, "marketCapUsd"),
            ParseDecimalOptional(item, "supply"),
            ParseDecimalOptional(item, "maxSupply"),
            ParseDecimalOptional(item, "vwap24Hr"),
            item.TryGetProperty("explorer", out var ex) ? ex.GetString() : null,
            timestamp);
    }

    private static decimal? ParseDecimalOptional(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var el))
        {
            return null;
        }

        var s = el.GetString();
        if (string.IsNullOrWhiteSpace(s))
        {
            return null;
        }

        return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var v) ? v : null;
    }

    private IReadOnlyList<CryptoAsset> GetMockAssets(int count)
    {
        var ts = DateTime.UtcNow;
        var mocks = new List<CryptoAsset>
        {
            new(
                "bitcoin",
                1,
                "BTC",
                "Bitcoin",
                65000 + _random.Next(-500, 500),
                _random.Next(-50, 50) / 10m,
                28_000_000_000m,
                1_200_000_000_000m,
                19_600_000m,
                21_000_000m,
                64800m,
                "https://blockchain.info/",
                ts),
            new(
                "ethereum",
                2,
                "ETH",
                "Ethereum",
                3500 + _random.Next(-50, 50),
                _random.Next(-40, 40) / 10m,
                15_000_000_000m,
                420_000_000_000m,
                120_000_000m,
                null,
                3520m,
                "https://etherscan.io/",
                ts),
            new(
                "solana",
                3,
                "SOL",
                "Solana",
                145 + _random.Next(-5, 5),
                _random.Next(-30, 30) / 10m,
                3_200_000_000m,
                68_000_000_000m,
                400_000_000m,
                null,
                144m,
                "https://solscan.io/",
                ts),
        };

        if (count <= mocks.Count)
        {
            return mocks.Take(count).ToList();
        }

        var extra = new List<CryptoAsset>();
        for (var i = 0; i < count; i++)
        {
            var template = mocks[i % mocks.Count];
            extra.Add(template with
            {
                Timestamp = ts,
                PriceUsd = template.PriceUsd is null
                    ? null
                    : template.PriceUsd + _random.Next(-3, 4) * (template.Symbol == "BTC" ? 10m : 0.5m),
            });
        }

        return extra;
    }
}
