using Crestline.Core.DTOs.Kyc;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crestline.Infrastructure.Services;

public sealed class KycService(
    AppDbContext dbContext,
    IKycStorageService storageService) : IKycService
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private static readonly TimeSpan DownloadUrlLifetime = TimeSpan.FromMinutes(10);

    private static readonly Dictionary<string, string> AllowedContentTypes =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png"
        };

    public async Task<KycDocumentDto> UploadDocumentAsync(
        Guid userId,
        KycUploadCommand command,
        CancellationToken cancellationToken = default)
    {
        if (command.FileSizeBytes <= 0 || command.FileSizeBytes > MaxFileSizeBytes)
        {
            throw new DomainValidationException(
                "KYC document must be between 1 byte and 5 MB.",
                new Dictionary<string, string[]>
                {
                    ["File"] = ["File size must be non-empty and at most 5 MB."]
                });
        }

        var safeFileName = Path.GetFileName(command.OriginalFileName ?? string.Empty).Trim();
        var extension = Path.GetExtension(safeFileName).ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(safeFileName) || !AllowedContentTypes.TryGetValue(extension, out var canonicalContentType))
        {
            throw new DomainValidationException(
                "Only PDF, JPG, JPEG, and PNG documents are supported.",
                new Dictionary<string, string[]>
                {
                    ["File"] = ["Allowed file extensions are .pdf, .jpg, .jpeg, and .png."]
                });
        }

        using var buffered = new MemoryStream();
        await command.Content.CopyToAsync(buffered, cancellationToken);

        if (buffered.Length <= 0 || buffered.Length > MaxFileSizeBytes)
        {
            throw new DomainValidationException(
                "KYC document must be between 1 byte and 5 MB.",
                new Dictionary<string, string[]>
                {
                    ["File"] = ["File size must be non-empty and at most 5 MB."]
                });
        }

        if (!MatchesMagicBytes(extension, buffered.GetBuffer().AsSpan(0, (int)Math.Min(buffered.Length, 8))))
        {
            throw new DomainValidationException(
                "Uploaded file contents do not match the declared file extension.",
                new Dictionary<string, string[]>
                {
                    ["File"] = ["File signature does not match a valid PDF, JPEG, or PNG document."]
                });
        }

        string? applicationReference = null;
        if (command.ProductApplicationId.HasValue)
        {
            var app = await dbContext.ProductApplications
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == command.ProductApplicationId.Value, cancellationToken);

            if (app is null)
                throw new NotFoundException("Linked product application was not found.");

            if (app.UserId != userId)
                throw new ForbiddenException("Cannot attach a document to another customer's application.");

            applicationReference = app.ReferenceNumber;
        }

        buffered.Position = 0;
        var stored = await storageService.UploadAsync(
            userId,
            safeFileName,
            canonicalContentType,
            buffered,
            cancellationToken);

        var now = DateTime.UtcNow;
        var document = new KycDocument
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ProductApplicationId = command.ProductApplicationId,
            DocumentType = command.DocumentType,
            OriginalFileName = safeFileName,
            ContentType = canonicalContentType,
            FileSizeBytes = buffered.Length,
            S3BucketName = stored.BucketName,
            S3ObjectKey = stored.ObjectKey,
            Status = KycStatus.Pending,
            UploadedAt = now
        };

        dbContext.KycDocuments.Add(document);

        var profile = await dbContext.CustomerProfiles
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (profile is not null && profile.KycStatus == KycStatus.NotSubmitted)
        {
            profile.KycStatus = KycStatus.Pending;
            profile.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new KycDocumentDto(
            document.Id,
            document.ProductApplicationId,
            applicationReference,
            document.DocumentType.ToString(),
            document.OriginalFileName,
            document.ContentType,
            document.FileSizeBytes,
            document.Status.ToString(),
            document.UploadedAt);
    }

    public async Task<IReadOnlyList<KycDocumentDto>> GetUserDocumentsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.KycDocuments
            .AsNoTracking()
            .Where(d => d.UserId == userId)
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new KycDocumentDto(
                d.Id,
                d.ProductApplicationId,
                d.ProductApplication != null ? d.ProductApplication.ReferenceNumber : null,
                d.DocumentType.ToString(),
                d.OriginalFileName,
                d.ContentType,
                d.FileSizeBytes,
                d.Status.ToString(),
                d.UploadedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<KycDownloadUrlDto> GetDocumentDownloadUrlAsync(
        Guid documentId,
        Guid requesterUserId,
        UserRole requesterRole,
        string apiBaseUrl,
        CancellationToken cancellationToken = default)
    {
        var document = await dbContext.KycDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);

        if (document is null)
            throw new NotFoundException("KYC document was not found.");

        if (document.UserId != requesterUserId &&
            requesterRole is not (UserRole.Admin or UserRole.SupportAgent))
        {
            throw new ForbiddenException("You do not have access to this KYC document.");
        }

        var (url, expiresAt) = await storageService.GetDownloadUrlAsync(
            document.S3BucketName,
            document.S3ObjectKey,
            document.OriginalFileName,
            DownloadUrlLifetime,
            cancellationToken);

        if (string.IsNullOrEmpty(url))
        {
            url = $"{apiBaseUrl.TrimEnd('/')}/api/kyc/documents/{document.Id:D}/local-file";
        }

        return new KycDownloadUrlDto(url, expiresAt);
    }

    public async Task DeleteDocumentAsync(
        Guid documentId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var document = await dbContext.KycDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);

        if (document is null)
            throw new NotFoundException("KYC document was not found.");

        if (document.UserId != userId)
            throw new ForbiddenException("You do not have permission to delete this KYC document.");

        if (document.Status != KycStatus.Pending)
        {
            throw new DomainValidationException(
                "Only pending KYC documents can be removed.",
                new Dictionary<string, string[]>
                {
                    ["Status"] = ["Reviewed documents cannot be deleted."]
                });
        }

        await storageService.DeleteAsync(document.S3BucketName, document.S3ObjectKey, cancellationToken);
        dbContext.KycDocuments.Remove(document);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<(Stream Content, string ContentType, string FileName)> OpenLocalDocumentAsync(
        Guid documentId,
        Guid requesterUserId,
        UserRole requesterRole,
        CancellationToken cancellationToken = default)
    {
        var document = await dbContext.KycDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);

        if (document is null)
            throw new NotFoundException("KYC document was not found.");

        if (document.UserId != requesterUserId &&
            requesterRole is not (UserRole.Admin or UserRole.SupportAgent))
        {
            throw new ForbiddenException("You do not have access to this KYC document.");
        }

        var opened = await storageService.OpenLocalFallbackAsync(
            document.S3ObjectKey,
            document.ContentType,
            document.OriginalFileName,
            cancellationToken);

        if (opened is null)
            throw new NotFoundException("Document file was not found in local development storage.");

        return opened.Value;
    }

    private static bool MatchesMagicBytes(string extension, ReadOnlySpan<byte> header)
    {
        return extension switch
        {
            ".pdf" => header.Length >= 4 &&
                      header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46,
            ".jpg" or ".jpeg" => header.Length >= 3 &&
                      header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => header.Length >= 8 &&
                      header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                      header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            _ => false
        };
    }
}
