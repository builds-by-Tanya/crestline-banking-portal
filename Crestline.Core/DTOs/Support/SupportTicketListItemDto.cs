namespace Crestline.Core.DTOs.Support;

public sealed record SupportTicketListItemDto(
    Guid Id,
    string TicketNumber,
    string Subject,
    string Category,
    string Priority,
    string Status,
    string CustomerName,
    string CustomerEmail,
    Guid? ProductApplicationId,
    string? ApplicationReferenceNumber,
    string? LatestSentiment,
    int MessageCount,
    DateTime CreatedAt,
    DateTime UpdatedAt
);
