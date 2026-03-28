namespace BlockBeat.Application.DTOs;

public record CryptoAssetDto(
    string Id,
    int Rank,
    string Symbol,
    string Name,
    decimal? PriceUsd,
    decimal? ChangePercent24Hr,
    decimal? VolumeUsd24Hr,
    decimal? MarketCapUsd,
    decimal? Supply,
    decimal? MaxSupply,
    decimal? Vwap24Hr,
    string? Explorer,
    DateTime Timestamp);
