namespace Crestline.Core.DTOs.Notifications;

public sealed record NotificationListResponse(
    IReadOnlyList<NotificationDto> Notifications,
    int UnreadCount
);
