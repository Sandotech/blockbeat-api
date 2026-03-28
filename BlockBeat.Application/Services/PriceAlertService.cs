using BlockBeat.Application.Common;
using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Application.DTOs;
using BlockBeat.Domain.Entities;

namespace BlockBeat.Application.Services;

public class PriceAlertService : IPriceAlertService
{
    private readonly IPriceAlertRepository _repository;

    public PriceAlertService(IPriceAlertRepository repository)
    {
        _repository = repository;
    }

    public async Task<PriceAlertDto> CreateAsync(CreatePriceAlertRequest request, CancellationToken cancellationToken)
    {
        var assetId = AssetIdNormalizer.Normalize(request.AssetId)
            ?? throw new ArgumentException("Invalid asset id.", nameof(request));

        if (request.ThresholdUsd <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request.ThresholdUsd), "Threshold must be greater than zero.");
        }

        string? ownerKey = null;
        if (!string.IsNullOrWhiteSpace(request.OwnerKey))
        {
            ownerKey = AlertOwnerKeyNormalizer.Normalize(request.OwnerKey)
                ?? throw new ArgumentException("Invalid owner key. Use alphanumeric characters, hyphen, or underscore, max 128 chars.");
        }

        var alert = new PriceAlert(
            Guid.NewGuid(),
            assetId,
            request.ThresholdUsd,
            request.Direction,
            ownerKey,
            IsEnabled: true,
            DateTime.UtcNow,
            LastTriggeredUtc: null);

        await _repository.AddAsync(alert, cancellationToken);
        return ToDto(alert);
    }

    public async Task<PriceAlertDto?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var alert = await _repository.GetAsync(id, cancellationToken);
        return alert is null ? null : ToDto(alert);
    }

    public async Task<IReadOnlyList<PriceAlertDto>> ListByOwnerKeyAsync(
        string ownerKey,
        CancellationToken cancellationToken)
    {
        var normalized = AlertOwnerKeyNormalizer.Normalize(ownerKey)
            ?? throw new ArgumentException("Invalid owner key.", nameof(ownerKey));

        var list = await _repository.ListByOwnerKeyAsync(normalized, cancellationToken);
        return list.Select(ToDto).ToList();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken) =>
        await _repository.DeleteAsync(id, cancellationToken);

    private static PriceAlertDto ToDto(PriceAlert a) =>
        new(
            a.Id,
            a.AssetId,
            a.ThresholdUsd,
            a.Direction,
            a.OwnerKey,
            a.IsEnabled,
            a.CreatedUtc,
            a.LastTriggeredUtc);
}
