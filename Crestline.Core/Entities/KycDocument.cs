using Crestline.Core.Enums;

namespace Crestline.Core.Entities;

public sealed class KycDocument
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public Guid? ProductApplicationId { get; set; }
    public KycDocumentType DocumentType { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string S3BucketName { get; set; } = string.Empty;
    public string S3ObjectKey { get; set; } = string.Empty;
    public KycStatus Status { get; set; } = KycStatus.Pending;
    public DateTime UploadedAt { get; set; }

    public User User { get; set; } = null!;
    public ProductApplication? ProductApplication { get; set; }
}
