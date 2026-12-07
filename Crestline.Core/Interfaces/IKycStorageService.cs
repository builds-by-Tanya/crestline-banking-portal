namespace Crestline.Core.Interfaces;

public sealed record StoredKycObject(string BucketName, string ObjectKey);

public interface IKycStorageService
{
    Task<StoredKycObject> UploadAsync(
        Guid userId,
        string originalFileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string bucketName,
        string objectKey,
        CancellationToken cancellationToken = default);

    Task<(string Url, DateTimeOffset ExpiresAt)> GetDownloadUrlAsync(
        string bucketName,
        string objectKey,
        string fileName,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default);

    Task<(Stream Content, string ContentType, string FileName)?> OpenLocalFallbackAsync(
        string objectKey,
        string contentType,
        string fileName,
        CancellationToken cancellationToken = default);
}
