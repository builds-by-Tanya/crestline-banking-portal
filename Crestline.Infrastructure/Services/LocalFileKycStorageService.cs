using Crestline.Core.Interfaces;

namespace Crestline.Infrastructure.Services;

public sealed class LocalFileKycStorageService(string rootDirectory) : IKycStorageService
{
    public const string LocalBucketMarker = "local-kyc-storage";
    private readonly string _basePath = Path.GetFullPath(rootDirectory);

    public async Task<StoredKycObject> UploadAsync(
        Guid userId,
        string originalFileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var objectKey = S3KycStorageService.BuildObjectKey(userId, originalFileName);
        var fullPath = ResolveSafePath(objectKey);

        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        if (content.CanSeek)
            content.Position = 0;

        await using var fileStream = File.Create(fullPath);
        await content.CopyToAsync(fileStream, cancellationToken);

        return new StoredKycObject(LocalBucketMarker, objectKey);
    }

    public Task DeleteAsync(
        string bucketName,
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(objectKey);
        if (File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }

    public Task<(string Url, DateTimeOffset ExpiresAt)> GetDownloadUrlAsync(
        string bucketName,
        string objectKey,
        string fileName,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default)
    {
        var expiresAt = DateTimeOffset.UtcNow.Add(expiresIn);
        return Task.FromResult((string.Empty, expiresAt));
    }

    public Task<(Stream Content, string ContentType, string FileName)?> OpenLocalFallbackAsync(
        string objectKey,
        string contentType,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolveSafePath(objectKey);
        if (!File.Exists(fullPath))
            return Task.FromResult<(Stream, string, string)?>(null);

        Stream stream = File.OpenRead(fullPath);
        return Task.FromResult<(Stream, string, string)?>((stream, contentType, fileName));
    }

    private string ResolveSafePath(string objectKey)
    {
        var relative = objectKey.Replace('/', Path.DirectorySeparatorChar);
        var combined = Path.GetFullPath(Path.Combine(_basePath, relative));
        if (!combined.StartsWith(_basePath + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new InvalidOperationException("Invalid KYC storage path.");

        return combined;
    }
}
