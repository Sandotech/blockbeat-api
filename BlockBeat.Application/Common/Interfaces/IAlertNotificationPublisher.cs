using BlockBeat.Application.DTOs;

namespace BlockBeat.Application.Common.Interfaces;

public interface IAlertNotificationPublisher
{
    Task PublishAsync(PriceAlertTriggeredNotificationDto notification, CancellationToken cancellationToken);
}
