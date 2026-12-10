namespace Crestline.Core.DTOs.Support;

public sealed record UpdateTicketRequest(
    string? Status,
    string? Priority,
    Guid? AssignedAgentUserId
);
