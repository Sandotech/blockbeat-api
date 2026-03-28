namespace BlockBeat.Application.DTOs;

public record CryptoAssetsPageDto(
    IReadOnlyList<CryptoAssetDto> Items,
    int Limit,
    int Offset,
    int Count);
