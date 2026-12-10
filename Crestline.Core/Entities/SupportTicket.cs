using Crestline.Core.Enums;

namespace Crestline.Core.Entities;

public sealed class SupportTicket
{
    public Guid Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public Guid CustomerUserId { get; set; }
    public Guid? AssignedAgentUserId { get; set; }
    public Guid? ProductApplicationId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public TicketCategory Category { get; set; }
    public TicketPriority Priority { get; set; } = TicketPriority.Normal;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public User CustomerUser { get; set; } = null!;
    public User? AssignedAgentUser { get; set; }
    public ProductApplication? ProductApplication { get; set; }
    public ICollection<TicketMessage> Messages { get; set; } = new List<TicketMessage>();
    public TicketAiAnalysis? AiAnalysis { get; set; }
}
