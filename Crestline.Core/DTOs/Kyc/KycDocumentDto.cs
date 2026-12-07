namespace Crestline.Core.DTOs.Kyc;

public sealed record KycDocumentDto(
    Guid Id,
    Guid? ProductApplicationId,
    string? ApplicationReferenceNumber,
    string DocumentType,
    string OriginalFileName,
    string ContentType,
    long FileSizeBytes,
    string Status,
    DateTime UploadedAt
);
