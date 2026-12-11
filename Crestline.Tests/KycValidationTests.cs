using Crestline.Core.DTOs.Kyc;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Crestline.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Crestline.Tests;

public sealed class KycValidationTests
{
    private sealed class StubKycStorageService : IKycStorageService
    {
        public int UploadCalls { get; private set; }

        public Task<StoredKycObject> UploadAsync(
            Guid userId,
            string originalFileName,
            string contentType,
            Stream content,
            CancellationToken cancellationToken = default)
        {
            UploadCalls++;
            return Task.FromResult(new StoredKycObject("test-bucket", $"kyc/{userId}/{originalFileName}"));
        }

        public Task DeleteAsync(string bucketName, string objectKey, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<(string Url, DateTimeOffset ExpiresAt)> GetDownloadUrlAsync(
            string bucketName, string objectKey, string fileName, TimeSpan expiresIn, CancellationToken cancellationToken = default) =>
            Task.FromResult(("https://example.com/presigned", DateTimeOffset.UtcNow.Add(expiresIn)));

        public Task<(Stream Content, string ContentType, string FileName)?> OpenLocalFallbackAsync(
            string objectKey, string contentType, string fileName, CancellationToken cancellationToken = default) =>
            Task.FromResult<(Stream, string, string)?>(null);
    }

    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"kyc-tests-{Guid.NewGuid():N}")
            .Options;
        return new AppDbContext(options);
    }

    private static async Task<Guid> SeedCustomerAsync(AppDbContext db)
    {
        var userId = Guid.NewGuid();
        db.Users.Add(new User
        {
            Id = userId,
            Email = "customer@kaveriinfra.in",
            PasswordHash = "hash",
            Role = UserRole.Customer,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            Profile = new CustomerProfile
            {
                Id = Guid.NewGuid(),
                FirstName = "Test",
                LastName = "Customer",
                PhoneNumber = "+15551234567",
                KycStatus = KycStatus.NotSubmitted,
                UpdatedAt = DateTimeOffset.UtcNow
            }
        });
        await db.SaveChangesAsync();
        return userId;
    }

    [Theory]
    [InlineData("passport.pdf", "application/pdf", new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D, 0x31, 0x2E, 0x34 })]
    [InlineData("license.jpg", "image/jpeg", new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 })]
    [InlineData("utility.png", "image/png", new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })]
    public async Task UploadDocument_WithValidMagicBytes_SucceedsAndUpdatesProfileToPending(
        string fileName,
        string contentType,
        byte[] headerBytes)
    {
        await using var db = CreateDbContext();
        var userId = await SeedCustomerAsync(db);
        var storage = new StubKycStorageService();
        var service = new KycService(db, storage);

        using var stream = new MemoryStream(headerBytes);
        var result = await service.UploadDocumentAsync(
            userId,
            new KycUploadCommand(KycDocumentType.Passport, null, fileName, contentType, headerBytes.Length, stream));

        Assert.Equal(1, storage.UploadCalls);
        Assert.Equal(fileName, result.OriginalFileName);
        Assert.Equal("Pending", result.Status);

        var profile = await db.CustomerProfiles.FirstAsync(p => p.UserId == userId);
        Assert.Equal(KycStatus.Pending, profile.KycStatus);
    }

    [Fact]
    public async Task UploadDocument_SpoofedPdfWithPlainText_ThrowsValidationException()
    {
        await using var db = CreateDbContext();
        var userId = await SeedCustomerAsync(db);
        var storage = new StubKycStorageService();
        var service = new KycService(db, storage);

        var bytes = "This is plain text disguised as a PDF"u8.ToArray();
        using var stream = new MemoryStream(bytes);

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            service.UploadDocumentAsync(
                userId,
                new KycUploadCommand(KycDocumentType.Passport, null, "spoofed.pdf", "application/pdf", bytes.Length, stream)));

        Assert.Equal(0, storage.UploadCalls);
    }

    [Fact]
    public async Task UploadDocument_OverFiveMegabytes_ThrowsValidationException()
    {
        await using var db = CreateDbContext();
        var userId = await SeedCustomerAsync(db);
        var storage = new StubKycStorageService();
        var service = new KycService(db, storage);

        var oversizedLength = KycService.MaxFileSizeBytes + 1;
        using var stream = new MemoryStream([0x25, 0x50, 0x44, 0x46]);

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            service.UploadDocumentAsync(
                userId,
                new KycUploadCommand(KycDocumentType.Passport, null, "large.pdf", "application/pdf", oversizedLength, stream)));

        Assert.Equal(0, storage.UploadCalls);
    }
}
