namespace Crestline.Core.DTOs.Review;

public sealed record ReviewKycDocumentRequest(
    string Status,
    string? Notes
);
