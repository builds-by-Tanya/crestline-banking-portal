namespace Crestline.Core.DTOs.Review;

public sealed record ReviewApplicationListItemDto(
    Guid Id,
    string ReferenceNumber,
    Guid UserId,
    string CustomerName,
    string CustomerEmail,
    string ProductCode,
    string ProductName,
    string ProductCategory,
    decimal? RequestedAmount,
    string Status,
    string CustomerKycStatus,
    int KycDocumentCount,
    DateTime SubmittedAt,
    DateTime UpdatedAt
);
