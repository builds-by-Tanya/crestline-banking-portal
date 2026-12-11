using Crestline.Core.Enums;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Crestline.Tests;

public sealed class SupportAiTests
{
    [Fact]
    public void ParseStructuredResponse_CleanJson_ParsesFieldsAndActions()
    {
        var json = """
        {
          "summary": "Customer is waiting on passport verification for loan CRB-2026-DEMO1.",
          "suggestedResponse": "Hello Maya, our team is reviewing your passport upload now.",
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
              "actionType": "SendStatusUpdate",
              "priority": "Medium"
            }
          ]
        }
        """;

        var (summary, response, actions) = BedrockTicketReasoningClient.ParseStructuredResponse(
            json,
            NullLogger.Instance);

        Assert.Contains("CRB-2026-DEMO1", summary);
        Assert.Contains("Hello Maya", response);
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
          "suggestedResponse": "The 4.15% APR applies to all Core Savings balances.",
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
    public async Task LocalFallback_FrustratedKycMessage_ReturnsNegativeSentimentAndDeEscalationDraft()
    {
        var fallback = new LocalSupportAiFallbackService();

        var sentiment = await fallback.AnalyzeAsync(
            "I uploaded my passport 5 days ago and it is still pending. This delay is frustrating.");

        Assert.Equal(SentimentLabel.Negative, sentiment.Label);
        Assert.True(sentiment.NegativeScore > sentiment.PositiveScore);

        var output = await fallback.GenerateAsync(new TicketReasoningInput(
            "SUP-2026-10001",
            "KYC passport still pending",
            "KycVerification",
            "Maya Patel",
            "Pending",
            "CRB-2026-DEMO1",
            "Fixed-Rate Personal Loan",
            "UnderReview",
            sentiment.Label,
            ResponseTone.DeEscalation,
            [
                new TicketMessageContext("Customer", "Still pending after 5 days.", DateTime.UtcNow)
            ],
            250000m));

        Assert.Contains("₹2,50,000", output.Summary);
        Assert.Contains("₹2,50,000", output.SuggestedResponse);
        Assert.Contains("apologize for the delay", output.SuggestedResponse);
        Assert.Contains(output.NextBestActions, a => a.ActionType == "VerifyKyc");
        Assert.Equal("local-fallback", output.ModelProvider);
    }
}
