using Crestline.Core.DTOs.Notifications;
using Crestline.Core.Enums;

namespace Crestline.Core.Interfaces;

public interface INotificationService
{
    Task<NotificationListResponse> GetUserNotificationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<NotificationDto> MarkAsReadAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task CreateInAppNotificationAsync(
        Guid userId,
        Guid? productApplicationId,
        NotificationType type,
        string title,
        string message,
        EmailDeliveryStatus emailDeliveryStatus = EmailDeliveryStatus.NotAttempted,
        CancellationToken cancellationToken = default);
}
