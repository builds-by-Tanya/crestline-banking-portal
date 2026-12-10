namespace Crestline.Core.DTOs.Support;

public sealed record CreateTicketRequest(
    string Subject,
    string Category,
    string Message,
    Guid? ProductApplicationId
);
