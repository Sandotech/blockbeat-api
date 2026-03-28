using BlockBeat.Application.DTOs;

namespace BlockBeat.Application.Common.Interfaces;

public interface IPriceAlertService
{
    Task<PriceAlertDto> CreateAsync(CreatePriceAlertRequest request, CancellationToken cancellationToken);

    Task<PriceAlertDto?> GetAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PriceAlertDto>> ListByOwnerKeyAsync(string ownerKey, CancellationToken cancellationToken);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
