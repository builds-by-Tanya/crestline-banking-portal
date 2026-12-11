using Crestline.Core.DTOs.Review;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Crestline.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Crestline.Tests;

public sealed class ApplicationReviewTests
{
    private sealed class StubExternalNotificationSender : IExternalNotificationSender
    {
        public List<DecisionEmailPayload> SentPayloads { get; } = [];

        public Task<EmailDeliveryStatus> SendApplicationDecisionAsync(
            DecisionEmailPayload payload,
            CancellationToken cancellationToken = default)
        {
            SentPayloads.Add(payload);
            return Task.FromResult(EmailDeliveryStatus.SimulatedLocal);
        }
    }

    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"review-tests-{Guid.NewGuid():N}")
            .Options;
        return new AppDbContext(options);
    }

    private static async Task<(Guid ApplicationId, Guid ReviewerId)> SeedApplicationAsync(
        AppDbContext db,
        ApplicationStatus initialStatus = ApplicationStatus.Submitted)
    {
        var customerId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var applicationId = Guid.NewGuid();

        db.Users.Add(new User
        {
            Id = customerId,
            Email = "applicant@meridianlogistics.in",
            PasswordHash = "hash",
            Role = UserRole.Customer,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            Profile = new CustomerProfile
            {
                Id = Guid.NewGuid(),
                FirstName = "Applicant",
                LastName = "User",
                PhoneNumber = "+15550001111",
                KycStatus = KycStatus.Verified,
                UpdatedAt = DateTimeOffset.UtcNow
            }
        });

        db.BankingProducts.Add(new BankingProduct
        {
            Id = productId,
            Code = "SAV-CORE",
            Name = "Core Savings Account",
            Category = ProductCategory.SavingsAccount,
            Description = "Savings",
            InterestRateApr = 4.15m,
            MinAnnualIncome = 0m,
            EligibilityNotes = "Eligible",
            RequiresRequestedAmount = false,
            IsActive = true
        });

        db.ProductApplications.Add(new ProductApplication
        {
            Id = applicationId,
            ReferenceNumber = "CRB-2026-TEST1",
            UserId = customerId,
            BankingProductId = productId,
            Status = initialStatus,
            SubmittedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        return (applicationId, reviewerId);
    }

    [Fact]
    public async Task UpdateStatus_SubmittedToUnderReviewToApproved_RecordsHistoryAndSendsNotification()
    {
        await using var db = CreateDbContext();
        var (appId, reviewerId) = await SeedApplicationAsync(db);
        var sender = new StubExternalNotificationSender();
        var service = new ApplicationReviewService(db, sender);

        var underReview = await service.UpdateApplicationStatusAsync(
            appId,
            reviewerId,
            UserRole.SupportAgent,
            new UpdateApplicationStatusRequest("UnderReview", "Review started"));

        Assert.Equal("UnderReview", underReview.Application.Status);
        Assert.Empty(sender.SentPayloads);

        var approved = await service.UpdateApplicationStatusAsync(
            appId,
            reviewerId,
            UserRole.Admin,
            new UpdateApplicationStatusRequest("Approved", "Verified income and KYC"));

        Assert.Equal("Approved", approved.Application.Status);
        Assert.Equal("SimulatedLocal", approved.EmailDeliveryStatus);
        Assert.Equal(2, approved.Application.StatusHistory.Count);
        Assert.Single(sender.SentPayloads);
        Assert.Equal(ApplicationStatus.Approved, sender.SentPayloads[0].Decision);
    }

    [Fact]
    public async Task UpdateStatus_RejectWithoutNotes_ThrowsValidationException()
    {
        await using var db = CreateDbContext();
        var (appId, reviewerId) = await SeedApplicationAsync(db);
        var sender = new StubExternalNotificationSender();
        var service = new ApplicationReviewService(db, sender);

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            service.UpdateApplicationStatusAsync(
                appId,
                reviewerId,
                UserRole.Admin,
                new UpdateApplicationStatusRequest("Rejected", "   ")));
    }

    [Theory]
    [InlineData(ApplicationStatus.Approved, "Rejected")]
    [InlineData(ApplicationStatus.Rejected, "Approved")]
    [InlineData(ApplicationStatus.Approved, "UnderReview")]
    public async Task UpdateStatus_ModifyingFinalizedApplication_ThrowsValidationException(
        ApplicationStatus currentStatus,
        string targetStatus)
    {
        await using var db = CreateDbContext();
        var (appId, reviewerId) = await SeedApplicationAsync(db, currentStatus);
        var sender = new StubExternalNotificationSender();
        var service = new ApplicationReviewService(db, sender);

        await Assert.ThrowsAsync<DomainValidationException>(() =>
            service.UpdateApplicationStatusAsync(
                appId,
                reviewerId,
                UserRole.Admin,
                new UpdateApplicationStatusRequest(targetStatus, "Attempted override")));
    }

    [Fact]
    public void BuildEmailContent_WithRequestedAmount_FormatsIndianRupees()
    {
        var payload = new DecisionEmailPayload(
            "rohan@meridianlogistics.in",
            "Rohan Verma",
            "CRB-2026-DEMO1",
            "Fixed-Rate Personal Loan",
            ApplicationStatus.Approved,
            "Approved for disbursement.",
            250000m);

        var (subject, textBody, htmlBody) = AwsNotificationSender.BuildEmailContent(payload);

        Assert.Contains("CRB-2026-DEMO1", subject);
        Assert.Contains("₹2,50,000.00 (INR)", textBody);
        Assert.Contains("₹2,50,000.00 (INR)", htmlBody);
    }
}
