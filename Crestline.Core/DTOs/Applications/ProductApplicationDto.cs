namespace Crestline.Core.DTOs.Applications;

public sealed record ProductApplicationDto(
    Guid Id,
    string ReferenceNumber,
    Guid UserId,
    Guid BankingProductId,
    string ProductCode,
    string ProductName,
    string ProductCategory,
    decimal? RequestedAmount,
    string? Purpose,
    string Status,
    int KycDocumentCount,
    DateTime SubmittedAt,
    DateTime UpdatedAt
);
