using Crestline.Core.DTOs.Notifications;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crestline.Infrastructure.Services;

public sealed class NotificationService(AppDbContext dbContext) : INotificationService
{
    public async Task<NotificationListResponse> GetUserNotificationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var notifications = await dbContext.Notifications
            .AsNoTracking()
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NotificationDto(
                n.Id,
                n.ProductApplicationId,
                n.Type.ToString(),
                n.Title,
                n.Message,
                n.IsRead,
                n.EmailDeliveryStatus.ToString(),
                n.CreatedAt,
                n.ReadAt))
            .ToListAsync(cancellationToken);

        var unreadCount = notifications.Count(n => !n.IsRead);
        return new NotificationListResponse(notifications, unreadCount);
    }

    public async Task<NotificationDto> MarkAsReadAsync(
        Guid notificationId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var notification = await dbContext.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId, cancellationToken);

        if (notification is null)
            throw new NotFoundException("Notification was not found.");

        if (notification.UserId != userId)
            throw new ForbiddenException("You do not have access to this notification.");

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return new NotificationDto(
            notification.Id,
            notification.ProductApplicationId,
            notification.Type.ToString(),
            notification.Title,
            notification.Message,
            notification.IsRead,
            notification.EmailDeliveryStatus.ToString(),
            notification.CreatedAt,
            notification.ReadAt);
    }

    public async Task MarkAllAsReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var unread = await dbContext.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync(cancellationToken);

        if (unread.Count == 0)
            return;

        var now = DateTime.UtcNow;
        foreach (var item in unread)
        {
            item.IsRead = true;
            item.ReadAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task CreateInAppNotificationAsync(
        Guid userId,
        Guid? productApplicationId,
        NotificationType type,
        string title,
        string message,
        EmailDeliveryStatus emailDeliveryStatus = EmailDeliveryStatus.NotAttempted,
        CancellationToken cancellationToken = default)
    {
        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ProductApplicationId = productApplicationId,
            Type = type,
            Title = title,
            Message = message,
            IsRead = false,
            EmailDeliveryStatus = emailDeliveryStatus,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Notifications.Add(notification);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
