using Crestline.Core.Enums;

namespace Crestline.Core.Entities;

public sealed class Notification
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? ProductApplicationId { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsRead { get; set; }
    public EmailDeliveryStatus EmailDeliveryStatus { get; set; } = EmailDeliveryStatus.NotAttempted;
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }

    public User User { get; set; } = null!;
    public ProductApplication? ProductApplication { get; set; }
}
