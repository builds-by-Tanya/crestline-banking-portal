namespace Crestline.Core.DTOs.Support;

public sealed record TicketMessageDto(
    Guid Id,
    Guid SenderUserId,
    string SenderName,
    string SenderRole,
    string Body,
    bool IsInternalNote,
    DateTime CreatedAt
);
