namespace Crestline.Core.DTOs.Support;

public sealed record AddTicketMessageRequest(
    string Body,
    bool IsInternalNote = false,
    string? Status = null
);
