using System.Reflection;
using Crestline.Api.Controllers;
using Crestline.Core.DTOs.Support;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Infrastructure.Persistence;
using Crestline.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Crestline.Tests;

public sealed class SupportTicketAuthTests
{
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"support-auth-tests-{Guid.NewGuid():N}")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public void SupportDeskController_RequiresSupportAgentOrAdminRole()
    {
        var authAttr = typeof(SupportDeskController).GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authAttr);
        Assert.Equal("SupportAgent,Admin", authAttr.Roles);
    }

    [Fact]
    public async Task GetTicketDetail_HidesInternalNotesAndAiFromCustomer_WhileStaffSeesBoth()
    {
        await using var db = CreateDbContext();
        var customerId = Guid.NewGuid();
        var otherCustomerId = Guid.NewGuid();
        var staffId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();

        db.Users.AddRange(
            new User
            {
                Id = customerId,
                Email = "rohan@meridianlogistics.in",
                PasswordHash = "hash",
                Role = UserRole.Customer,
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                Profile = new CustomerProfile
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Rohan",
                    LastName = "Verma",
                    PhoneNumber = "+919876543210",
                    KycStatus = KycStatus.Pending,
                    UpdatedAt = DateTimeOffset.UtcNow
                }
            },
            new User
            {
                Id = staffId,
                Email = "support@crestlinebank.in",
                PasswordHash = "hash",
                Role = UserRole.SupportAgent,
                IsActive = true,
                CreatedAt = DateTimeOffset.UtcNow,
                Profile = new CustomerProfile
                {
                    Id = Guid.NewGuid(),
                    FirstName = "Crestline",
                    LastName = "Support",
                    PhoneNumber = "+919810000001",
                    KycStatus = KycStatus.Verified,
                    UpdatedAt = DateTimeOffset.UtcNow
                }
            });

        db.SupportTickets.Add(new SupportTicket
        {
            Id = ticketId,
            TicketNumber = "SUP-2026-88888",
            CustomerUserId = customerId,
            Subject = "Loan KYC check",
            Category = TicketCategory.KycVerification,
            Priority = TicketPriority.High,
            Status = TicketStatus.InProgress,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Messages =
            [
                new TicketMessage
                {
                    Id = Guid.NewGuid(),
                    SenderUserId = customerId,
                    SenderRole = "Customer",
                    Body = "Public customer inquiry",
                    IsInternalNote = false,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-5)
                },
                new TicketMessage
                {
                    Id = Guid.NewGuid(),
                    SenderUserId = staffId,
                    SenderRole = "SupportAgent",
                    Body = "Confidential internal underwriting escalation note",
                    IsInternalNote = true,
                    CreatedAt = DateTime.UtcNow.AddMinutes(-2)
                }
            ],
            AiAnalysis = new TicketAiAnalysis
            {
                Id = Guid.NewGuid(),
                SupportTicketId = ticketId,
                Summary = "Internal AI summary",
                Sentiment = SentimentLabel.Negative,
                SentimentPositiveScore = 0.05m,
                SentimentNegativeScore = 0.80m,
                SentimentNeutralScore = 0.10m,
                SentimentMixedScore = 0.05m,
                SuggestedResponse = "Draft reply",
                ResponseTone = "Standard",
                NextBestActionsJson = "[]",
                ModelProvider = "local-fallback",
                AnalyzedAt = DateTime.UtcNow
            }
        });

        await db.SaveChangesAsync();

        var service = new SupportTicketService(db);

        var customerView = await service.GetTicketDetailAsync(ticketId, customerId, UserRole.Customer);
        Assert.Single(customerView.Messages);
        Assert.DoesNotContain(customerView.Messages, m => m.IsInternalNote);
        Assert.Null(customerView.LatestAnalysis);

        var staffView = await service.GetTicketDetailAsync(ticketId, staffId, UserRole.SupportAgent);
        Assert.Equal(2, staffView.Messages.Count);
        Assert.Contains(staffView.Messages, m => m.IsInternalNote);
        Assert.NotNull(staffView.LatestAnalysis);
        Assert.Equal("+919876543210", staffView.CustomerPhoneNumber);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.GetTicketDetailAsync(ticketId, otherCustomerId, UserRole.Customer));

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            service.AddMessageAsync(
                ticketId,
                otherCustomerId,
                UserRole.Customer,
                new AddTicketMessageRequest("Unauthorized reply")));
    }
}
