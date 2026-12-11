namespace Crestline.Core.DTOs.Support;

public sealed record SupportTicketDetailDto(
    Guid Id,
    string TicketNumber,
    Guid CustomerUserId,
    string CustomerName,
    string CustomerEmail,
    string CustomerPhoneNumber,
    string CustomerKycStatus,
    Guid? AssignedAgentUserId,
    Guid? ProductApplicationId,
    string? ApplicationReferenceNumber,
    string? ApplicationProductName,
    string? ApplicationStatus,
    decimal? ApplicationRequestedAmount,
    string Subject,
    string Category,
    string Priority,
    string Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    IReadOnlyList<TicketMessageDto> Messages,
    TicketAiAnalysisDto? LatestAnalysis
);
