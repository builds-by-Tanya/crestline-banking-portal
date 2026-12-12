using System.Net;
using System.Text;
using System.Text.Json;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Interfaces;
using Crestline.Core.Options;
using Crestline.Infrastructure.Persistence;
using Crestline.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Crestline.Tests;

public sealed class SupportAiTests
{
    private sealed class ThrowingSentimentAnalyzer : ISentimentAnalyzer
    {
        public Task<SentimentResult> AnalyzeAsync(string text, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Simulated sentiment failure");
    }

    private sealed class ThrowingReasoningClient : ITicketReasoningClient
    {
        public Task<TicketReasoningOutput> GenerateAsync(TicketReasoningInput input, CancellationToken cancellationToken = default) =>
            throw new HttpRequestException("Simulated upstream LLM rate limit or outage");
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public string? LastRequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            if (request.Content is not null)
            {
                LastRequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
            }
            return handler(request);
        }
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

        var (summary, response, actions) = StructuredTicketResponseParser.ParseStructuredResponse(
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

        var (summary, _, actions) = StructuredTicketResponseParser.ParseStructuredResponse(
            fenced,
            NullLogger.Instance);

        Assert.Equal("Customer asked about savings APR.", summary);
        Assert.Single(actions);
    }

    [Fact]
    public void ParseStructuredResponse_MalformedPayload_ThrowsInvalidOperationException()
    {
        Assert.Throws<InvalidOperationException>(() =>
            StructuredTicketResponseParser.ParseStructuredResponse(
                "not valid json at all",
                NullLogger.Instance));
    }

    [Fact]
    public async Task VaderSentimentAnalyzer_DetectsNegativePositiveNeutralAndMixedMessages()
    {
        var vader = new VaderSentimentAnalyzer();

        var negative = await vader.AnalyzeAsync(
            "This delay is terrible and completely unacceptable. Still pending and frustrating!");
        var positive = await vader.AnalyzeAsync(
            "Thank you so much for the wonderful, fast and helpful onboarding experience!");
        var neutral = await vader.AnalyzeAsync(
            "What are the branch hours on Saturday?");
        var mixed = await vader.AnalyzeAsync(
            "Thank you for the helpful quick signup, however the terrible delay and error is frustrating.");

        Assert.Equal(SentimentLabel.Negative, negative.Label);
        Assert.True(negative.NegativeScore > negative.PositiveScore);
        Assert.Equal(SentimentLabel.Positive, positive.Label);
        Assert.True(positive.PositiveScore > positive.NegativeScore);
        Assert.Equal(SentimentLabel.Neutral, neutral.Label);
        Assert.Equal(SentimentLabel.Mixed, mixed.Label);
        Assert.True(mixed.MixedScore > 0m);
    }

    [Fact]
    public async Task FreeTierLlmClient_GroqProvider_ParsesChatCompletionJson()
    {
        var groqEnvelope = """
        {
          "choices": [
            {
              "message": {
                "content": "{\"summary\":\"Customer awaits verification for ₹3,50,000 loan.\",\"suggestedResponse\":\"Dear Rohan, your KYC document is under priority review.\",\"nextBestActions\":[{\"title\":\"Verify KYC\",\"rationale\":\"Document pending.\",\"actionType\":\"VerifyKyc\",\"priority\":\"High\"}]}"
              }
            }
          ]
        }
        """;

        var stub = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(groqEnvelope, Encoding.UTF8, "application/json")
        });

        using var httpClient = new HttpClient(stub);
        var client = new FreeTierLlmReasoningClient(
            httpClient,
            Options.Create(new AiAssistantOptions
            {
                Provider = "Groq",
                ApiKey = "test-groq-key",
                Model = "llama-3.3-70b-versatile"
            }),
            NullLogger<FreeTierLlmReasoningClient>.Instance);

        var output = await client.GenerateAsync(new TicketReasoningInput(
            "SUP-2026-10001",
            "KYC pending",
            "KycVerification",
            "Rohan Verma",
            "Pending",
            "CRB-2026-DEMO1",
            "Fixed-Rate Personal Loan",
            "UnderReview",
            SentimentLabel.Negative,
            ResponseTone.DeEscalation,
            [new TicketMessageContext("Customer", "Still pending.", DateTime.UtcNow)],
            350000m));

        Assert.Equal("groq (llama-3.3-70b-versatile) + vader", output.ModelProvider);
        Assert.Contains("₹3,50,000", output.Summary);
        Assert.Equal("https://api.groq.com/openai/v1/chat/completions", stub.LastRequest?.RequestUri?.ToString());
        using var reqDoc = JsonDocument.Parse(stub.LastRequestBody!);
        var sentUserPrompt = reqDoc.RootElement.GetProperty("messages")[1].GetProperty("content").GetString();
        Assert.Contains("₹3,50,000", sentUserPrompt);
    }

    [Fact]
    public async Task FreeTierLlmClient_GeminiProvider_ParsesGenerateContentJson()
    {
        var geminiEnvelope = """
        {
          "candidates": [
            {
              "content": {
                "parts": [
                  {
                    "text": "{\"summary\":\"Customer inquired about ₹1,50,000 Fixed Deposit payout.\",\"suggestedResponse\":\"Dear Rohan, interest on your ₹1,50,000 deposit can be paid quarterly or at maturity.\",\"nextBestActions\":[{\"title\":\"Send payout schedule\",\"rationale\":\"Share FD payout details.\",\"actionType\":\"SendFollowUp\",\"priority\":\"Low\"}]}"
                  }
                ]
              }
            }
          ]
        }
        """;

        var stub = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(geminiEnvelope, Encoding.UTF8, "application/json")
        });

        using var httpClient = new HttpClient(stub);
        var client = new FreeTierLlmReasoningClient(
            httpClient,
            Options.Create(new AiAssistantOptions
            {
                Provider = "Gemini",
                ApiKey = "test-gemini-key",
                Model = "gemini-2.5-flash"
            }),
            NullLogger<FreeTierLlmReasoningClient>.Instance);

        var output = await client.GenerateAsync(new TicketReasoningInput(
            "SUP-2026-10003",
            "FD payout inquiry",
            "ProductInquiry",
            "Rohan Verma",
            "Verified",
            "CRB-2026-DEMO2",
            "12-Month Fixed Deposit",
            "Approved",
            SentimentLabel.Positive,
            ResponseTone.Standard,
            [new TicketMessageContext("Customer", "How is interest paid?", DateTime.UtcNow)],
            150000m));

        Assert.Equal("gemini (gemini-2.5-flash) + vader", output.ModelProvider);
        Assert.Contains("₹1,50,000", output.SuggestedResponse);
        Assert.Contains("generativelanguage.googleapis.com", stub.LastRequest?.RequestUri?.ToString());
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
    public async Task SupportAiAssistant_FallbackOnUpstreamFailure_PersistsAnalysis()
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
            new ThrowingSentimentAnalyzer(),
            new ThrowingReasoningClient(),
            new LocalSupportAiFallbackService(),
            allowFallbackOnError: true,
            NullLogger<SupportAiAssistantService>.Instance);

        var analysis = await service.AnalyzeTicketAsync(ticketId, ResponseTone.DeEscalation);

        Assert.Equal("Negative", analysis.Sentiment);
        Assert.Equal("local-fallback", analysis.ModelProvider);
        Assert.NotEmpty(analysis.Summary);
        Assert.NotEmpty(analysis.SuggestedResponse);
        Assert.NotEmpty(analysis.NextBestActions);
    }
}
