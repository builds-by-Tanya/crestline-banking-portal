namespace Crestline.Core.DTOs.Notifications;

public sealed record NotificationDto(
    Guid Id,
    Guid? ProductApplicationId,
    string Type,
    string Title,
    string Message,
    bool IsRead,
    string EmailDeliveryStatus,
    DateTime CreatedAt,
    DateTime? ReadAt
);
