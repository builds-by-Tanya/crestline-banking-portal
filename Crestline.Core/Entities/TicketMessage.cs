namespace Crestline.Core.Entities;

public sealed class TicketMessage
{
    public Guid Id { get; set; }
    public Guid SupportTicketId { get; set; }
    public Guid SenderUserId { get; set; }
    public string SenderRole { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public bool IsInternalNote { get; set; }
    public DateTime CreatedAt { get; set; }

    public SupportTicket SupportTicket { get; set; } = null!;
    public User SenderUser { get; set; } = null!;
}
