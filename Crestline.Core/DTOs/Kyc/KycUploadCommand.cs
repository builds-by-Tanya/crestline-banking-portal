using Crestline.Core.Enums;

namespace Crestline.Core.DTOs.Kyc;

public sealed record KycUploadCommand(
    KycDocumentType DocumentType,
    Guid? ProductApplicationId,
    string OriginalFileName,
    string ContentType,
    long FileSizeBytes,
    Stream Content
);
