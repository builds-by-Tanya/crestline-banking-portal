using Amazon.S3;
using Amazon.S3.Model;
using Crestline.Core.Interfaces;
using Crestline.Core.Options;
using Microsoft.Extensions.Options;

namespace Crestline.Infrastructure.Services;

public sealed class S3KycStorageService(
    IAmazonS3 s3Client,
    IOptions<AwsOptions> awsOptions) : IKycStorageService
{
    private readonly AwsOptions _options = awsOptions.Value;

    public async Task<StoredKycObject> UploadAsync(
        Guid userId,
        string originalFileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.S3BucketName))
            throw new InvalidOperationException("AWS:S3BucketName must be configured for S3 KYC uploads.");

        var objectKey = BuildObjectKey(userId, originalFileName);
        if (content.CanSeek)
            content.Position = 0;

        var request = new PutObjectRequest
        {
            BucketName = _options.S3BucketName,
            Key = objectKey,
            InputStream = content,
            AutoCloseStream = false,
            ContentType = contentType,
            ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256
        };

        await s3Client.PutObjectAsync(request, cancellationToken);
        return new StoredKycObject(_options.S3BucketName, objectKey);
    }

    public async Task DeleteAsync(
        string bucketName,
        string objectKey,
        CancellationToken cancellationToken = default)
    {
        var request = new DeleteObjectRequest
        {
            BucketName = bucketName,
            Key = objectKey
        };
        await s3Client.DeleteObjectAsync(request, cancellationToken);
    }

    public async Task<(string Url, DateTimeOffset ExpiresAt)> GetDownloadUrlAsync(
        string bucketName,
        string objectKey,
        string fileName,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default)
    {
        var expiresAt = DateTimeOffset.UtcNow.Add(expiresIn);
        var safeFileName = Path.GetFileName(fileName).Replace("\"", string.Empty);

        var request = new GetPreSignedUrlRequest
        {
            BucketName = bucketName,
            Key = objectKey,
            Verb = HttpVerb.GET,
            Expires = expiresAt.UtcDateTime,
            ResponseHeaderOverrides = new ResponseHeaderOverrides
            {
                ContentDisposition = $"inline; filename=\"{safeFileName}\""
            }
        };

        var url = await s3Client.GetPreSignedURLAsync(request);
        return (url, expiresAt);
    }

    public Task<(Stream Content, string ContentType, string FileName)?> OpenLocalFallbackAsync(
        string objectKey,
        string contentType,
        string fileName,
        CancellationToken cancellationToken = default) =>
        Task.FromResult<(Stream, string, string)?>(null);

    internal static string BuildObjectKey(Guid userId, string originalFileName)
    {
        var ext = Path.GetExtension(originalFileName).ToLowerInvariant();
        var now = DateTime.UtcNow;
        return $"kyc/{userId:D}/{now:yyyy}/{now:MM}/{Guid.NewGuid():N}{ext}";
    }
}
