using System.Text;
using Amazon.Runtime;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Crestline.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Crestline.Tests;

public sealed class SupportAiTests
{
    private sealed class ThrowingAwsSentimentAnalyzer : ISentimentAnalyzer
    {
        public Task<SentimentResult> AnalyzeAsync(string text, CancellationToken cancellationToken = default) =>
            throw new AmazonClientException("Simulated missing AWS credentials");
    }

    private sealed class ThrowingAwsReasoningClient : ITicketReasoningClient
    {
        public Task<TicketReasoningOutput> GenerateAsync(TicketReasoningInput input, CancellationToken cancellationToken = default) =>
            throw new AmazonClientException("Simulated missing Bedrock credentials");
    }

    [Fact]
    public void ParseStructuredResponse_CleanJson_ParsesFieldsAndActions()
    {
        var json = """
        {
          "summary": "Customer is waiting on passport verification for loan CRB-2026-DEMO1.",
          "suggestedResponse": "Hello Rohan, our team is reviewing your passport upload now.",
          "nextBestActions": [
            {
              "title": "Verify passport document",
              "rationale": "KYC status is still Pending.",
              "actionType": "VerifyKyc",
              "priority": "High"
            },
            {
              "title": "Send status update",
              "rationale": "Confirm timeline expectations.",
              "actionType": "SendFollowUp",
              "priority": "Medium"
            }
          ]
        }
        """;

        var (summary, response, actions) = BedrockTicketReasoningClient.ParseStructuredResponse(
            json,
            NullLogger.Instance);

        Assert.Contains("CRB-2026-DEMO1", summary);
        Assert.Contains("Hello Rohan", response);
        Assert.Equal(2, actions.Count);
        Assert.Equal("VerifyKyc", actions[0].ActionType);
    }

    [Fact]
    public void ParseStructuredResponse_WithMarkdownFences_StripsFencesSuccessfully()
    {
        var fenced = """
        ```json
        {
          "summary": "Customer asked about savings APR.",
          "suggestedResponse": "The 4.15% p.a. rate applies to all Core Savings balances.",
          "nextBestActions": []
        }
        ```
        """;

        var (summary, _, actions) = BedrockTicketReasoningClient.ParseStructuredResponse(
            fenced,
            NullLogger.Instance);

        Assert.Equal("Customer asked about savings APR.", summary);
        Assert.Single(actions);
    }

    [Fact]
    public void ParseStructuredResponse_MalformedPayload_ThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() =>
            BedrockTicketReasoningClient.ParseStructuredResponse(
                "not valid json at all",
                NullLogger.Instance));
    }

    [Fact]
    public async Task LocalFallback_FrustratedKycMessage_ReturnsNegativeSentimentAndAllFourOutputs()
    {
        var fallback = new LocalSupportAiFallbackService();

        var sentiment = await fallback.AnalyzeAsync(
            "I uploaded my KYC document 4 days ago and it is still pending. This delay is frustrating.");

        Assert.Equal(SentimentLabel.Negative, sentiment.Label);
        Assert.True(sentiment.NegativeScore > sentiment.PositiveScore);

        var baseInput = new TicketReasoningInput(
            "SUP-2026-10001",
            "KYC document pending",
            "KycVerification",
            "Rohan Verma",
            "Pending",
            "CRB-2026-DEMO1",
            "Fixed-Rate Personal Loan",
            "UnderReview",
            sentiment.Label,
            ResponseTone.DeEscalation,
            [
                new TicketMessageContext("Customer", "Still pending after 4 days.", DateTime.UtcNow)
            ],
            350000m);

        var deEscalation = await fallback.GenerateAsync(baseInput);
        var concise = await fallback.GenerateAsync(baseInput with { Tone = ResponseTone.Concise });
        var standard = await fallback.GenerateAsync(baseInput with { Tone = ResponseTone.Standard });

        Assert.Contains("₹3,50,000", deEscalation.Summary);
        Assert.Contains("₹3,50,000", deEscalation.SuggestedResponse);
        Assert.Contains("apologize for the delay", deEscalation.SuggestedResponse);
        Assert.NotEqual(deEscalation.SuggestedResponse, concise.SuggestedResponse);
        Assert.NotEqual(concise.SuggestedResponse, standard.SuggestedResponse);
        Assert.Contains(deEscalation.NextBestActions, a => a.ActionType == "VerifyKyc");
        Assert.Contains(deEscalation.NextBestActions, a => a.ActionType == "EscalatePriority");
        Assert.Equal("local-fallback", deEscalation.ModelProvider);
    }

    [Fact]
    public async Task LocalFallback_MixedAndPositiveMessages_MapsExpectedSentiments()
    {
        var fallback = new LocalSupportAiFallbackService();

        var mixed = await fallback.AnalyzeAsync(
            "Thanks for the smooth KYC upload, though my card application has been delayed and still pending.");
        var positive = await fallback.AnalyzeAsync(
            "Thank you for the helpful onboarding experience, I am pleased with the portal.");
        var neutral = await fallback.AnalyzeAsync(
            "What are the branch hours on Saturday?");

        Assert.Equal(SentimentLabel.Mixed, mixed.Label);
        Assert.Equal(SentimentLabel.Positive, positive.Label);
        Assert.Equal(SentimentLabel.Neutral, neutral.Label);
    }

    [Fact]
    public void ComprehendTruncate_RespectsMaxUtf8ByteLimit()
    {
        var text = new string('₹', 2000); // 3 bytes per char in UTF-8
        var truncated = ComprehendSentimentAnalyzer.TruncateToUtf8Limit(text, 4900);

        Assert.True(Encoding.UTF8.GetByteCount(truncated) <= 4900);
        Assert.True(truncated.Length > 1000);
    }

    [Fact]
    public async Task SupportAiAssistant_DevFallbackOnMissingAwsCredentials_PersistsAnalysis()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"ai-dev-fallback-{Guid.NewGuid():N}")
            .Options;
        await using var db = new AppDbContext(options);

        var customerId = Guid.NewGuid();
        var ticketId = Guid.NewGuid();
        db.Users.Add(new User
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
        });
        db.SupportTickets.Add(new SupportTicket
        {
            Id = ticketId,
            TicketNumber = "SUP-2026-99999",
            CustomerUserId = customerId,
            Subject = "KYC verification pending",
            Category = TicketCategory.KycVerification,
            Priority = TicketPriority.High,
            Status = TicketStatus.Open,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            Messages =
            [
                new TicketMessage
                {
                    Id = Guid.NewGuid(),
                    SenderUserId = customerId,
                    SenderRole = "Customer",
                    Body = "My verification has been pending for days and I am frustrated.",
                    IsInternalNote = false,
                    CreatedAt = DateTime.UtcNow
                }
            ]
        });
        await db.SaveChangesAsync();

        var service = new SupportAiAssistantService(
            db,
            new ThrowingAwsSentimentAnalyzer(),
            new ThrowingAwsReasoningClient(),
            new LocalSupportAiFallbackService(),
            allowDevCredentialFallback: true,
            NullLogger<SupportAiAssistantService>.Instance);

        var analysis = await service.AnalyzeTicketAsync(ticketId, ResponseTone.DeEscalation);

        Assert.Equal("Negative", analysis.Sentiment);
        Assert.Equal("local-fallback", analysis.ModelProvider);
        Assert.NotEmpty(analysis.Summary);
        Assert.NotEmpty(analysis.SuggestedResponse);
        Assert.NotEmpty(analysis.NextBestActions);
    }
}
