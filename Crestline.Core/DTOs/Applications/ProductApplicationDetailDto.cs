using Crestline.Core.DTOs.Kyc;

namespace Crestline.Core.DTOs.Applications;

public sealed record ProductApplicationDetailDto(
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
    string? DecisionNotes,
    DateTime? ReviewedAt,
    DateTime SubmittedAt,
    DateTime UpdatedAt,
    IReadOnlyList<ApplicationStatusHistoryDto> StatusHistory,
    IReadOnlyList<KycDocumentDto> KycDocuments
);
