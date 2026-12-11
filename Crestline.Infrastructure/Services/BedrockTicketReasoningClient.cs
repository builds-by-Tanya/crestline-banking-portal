using System.Text.Json;
using Amazon.BedrockRuntime;
using Amazon.BedrockRuntime.Model;
using Crestline.Core.DTOs.Support;
using Crestline.Core.Enums;
using Crestline.Core.Formatting;
using Crestline.Core.Interfaces;
using Crestline.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crestline.Infrastructure.Services;

public sealed class BedrockTicketReasoningClient(
    IAmazonBedrockRuntime bedrockClient,
    IOptions<AwsOptions> awsOptions,
    ILogger<BedrockTicketReasoningClient> logger) : ITicketReasoningClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly AwsOptions _options = awsOptions.Value;

    public async Task<TicketReasoningOutput> GenerateAsync(
        TicketReasoningInput input,
        CancellationToken cancellationToken = default)
    {
        var modelId = string.IsNullOrWhiteSpace(_options.BedrockModelId)
            ? "amazon.nova-lite-v1:0"
            : _options.BedrockModelId;

        var systemPrompt =
            "You are an internal support operations assistant for Crestline Banking, a regulated retail bank operating in India. " +
            "Return ONLY a single valid JSON object with no markdown commentary outside the JSON. " +
            "Schema: {\"summary\": string, \"suggestedResponse\": string, \"nextBestActions\": [{\"title\": string, \"rationale\": string, \"actionType\": string, \"priority\": string}]}. " +
            "Rules: " +
            "1) summary: 2-3 crisp, factual sentences summarizing the customer's issue and current status. " +
            "2) suggestedResponse: polite, grounded retail banking reply matching the requested tone (Standard, Concise, or DeEscalation). Never fabricate account balances, dates, or guaranteed approvals. " +
            "3) Currency: Use Indian Rupees (INR / ₹) with Indian numbering (for example ₹2,50,000 or ₹50,000) exclusively for all monetary figures, income thresholds, and loan/deposit amounts; never reference USD or $. " +
            "4) nextBestActions: 2-4 concrete operational steps with actionType from [ReviewApplication, VerifyKyc, RequestDocument, EscalatePriority, UpdateStatus, SendFollowUp] and priority from [High, Medium, Low].";

        var messagesText = string.Join(
            "\n",
            input.Messages.Select(m => $"[{m.CreatedAt:yyyy-MM-dd HH:mm} UTC] {m.SenderRole}: {m.Body}"));

        var amountClause = input.ApplicationRequestedAmount.HasValue
            ? $", Requested Amount: {InrFormatter.Format(input.ApplicationRequestedAmount.Value)}"
            : string.Empty;

        var appContext = string.IsNullOrWhiteSpace(input.ApplicationReferenceNumber)
            ? "Linked Application: None"
            : $"Linked Application: {input.ApplicationReferenceNumber} ({input.ApplicationProductName}{amountClause}, Status: {input.ApplicationStatus})";

        var userPrompt =
            $"Ticket Number: {input.TicketNumber}\n" +
            $"Subject: {input.Subject}\n" +
            $"Category: {input.Category}\n" +
            $"Customer: {input.CustomerName} (KYC Status: {input.CustomerKycStatus})\n" +
            $"{appContext}\n" +
            $"Detected Customer Sentiment: {input.Sentiment}\n" +
            $"Requested Response Tone: {input.Tone}\n\n" +
            $"Conversation History:\n{messagesText}\n\n" +
            "Generate the JSON response now.";

        var request = new ConverseRequest
        {
            ModelId = modelId,
            System = [new SystemContentBlock { Text = systemPrompt }],
            Messages =
            [
                new Message
                {
                    Role = ConversationRole.User,
                    Content = [new ContentBlock { Text = userPrompt }]
                }
            ],
            InferenceConfig = new InferenceConfiguration
            {
                MaxTokens = 1200,
                Temperature = 0.2f
            }
        };

        var response = await bedrockClient.ConverseAsync(request, cancellationToken);
        var rawText = response.Output?.Message?.Content?
            .FirstOrDefault(c => !string.IsNullOrWhiteSpace(c.Text))?.Text;

        if (string.IsNullOrWhiteSpace(rawText))
            throw new InvalidOperationException("Bedrock returned an empty response.");

        var parsed = ParseStructuredResponse(rawText, logger);
        return new TicketReasoningOutput(
            parsed.Summary,
            parsed.SuggestedResponse,
            parsed.NextBestActions,
            $"aws-bedrock+comprehend ({modelId})");
    }

    internal static (string Summary, string SuggestedResponse, IReadOnlyList<NextBestActionDto> NextBestActions)
        ParseStructuredResponse(string rawText, ILogger logger)
    {
        var cleaned = StripCodeFences(rawText);
        var startIdx = cleaned.IndexOf('{');
        var endIdx = cleaned.LastIndexOf('}');
        if (startIdx >= 0 && endIdx > startIdx)
        {
            cleaned = cleaned[startIdx..(endIdx + 1)];
        }

        try
        {
            var payload = JsonSerializer.Deserialize<BedrockPayload>(cleaned, JsonOptions);
            if (payload is null ||
                string.IsNullOrWhiteSpace(payload.Summary) ||
                string.IsNullOrWhiteSpace(payload.SuggestedResponse))
            {
                throw new JsonException("Missing required summary or suggestedResponse fields.");
            }

            var actions = (payload.NextBestActions ?? [])
                .Where(a => !string.IsNullOrWhiteSpace(a.Title))
                .Take(4)
                .Select(a => new NextBestActionDto(
                    a.Title.Trim(),
                    string.IsNullOrWhiteSpace(a.Rationale) ? "Follow standard support procedure." : a.Rationale.Trim(),
                    string.IsNullOrWhiteSpace(a.ActionType) ? "SendStatusUpdate" : a.ActionType.Trim(),
                    string.IsNullOrWhiteSpace(a.Priority) ? "Medium" : a.Priority.Trim()))
                .ToList();

            if (actions.Count == 0)
            {
                actions.Add(new NextBestActionDto(
                    "Send customer update",
                    "Confirm next steps and expected handling window with the customer.",
                    "SendStatusUpdate",
                    "Medium"));
            }

            return (payload.Summary.Trim(), payload.SuggestedResponse.Trim(), actions);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to parse structured JSON from Bedrock response.");
            throw new InvalidOperationException("Bedrock output was not valid structured JSON.", ex);
        }
    }

    private static string StripCodeFences(string text)
    {
        var trimmed = text.Trim();
        if (!trimmed.StartsWith("```", StringComparison.Ordinal))
            return trimmed;

        var firstNewline = trimmed.IndexOf('\n');
        if (firstNewline >= 0)
        {
            trimmed = trimmed[(firstNewline + 1)..];
        }

        var lastFence = trimmed.LastIndexOf("```", StringComparison.Ordinal);
        if (lastFence >= 0)
        {
            trimmed = trimmed[..lastFence];
        }

        return trimmed.Trim();
    }

    private sealed class BedrockPayload
    {
        public string Summary { get; set; } = string.Empty;
        public string SuggestedResponse { get; set; } = string.Empty;
        public List<BedrockActionItem>? NextBestActions { get; set; }
    }

    private sealed class BedrockActionItem
    {
        public string Title { get; set; } = string.Empty;
        public string Rationale { get; set; } = string.Empty;
        public string ActionType { get; set; } = string.Empty;
        public string Priority { get; set; } = string.Empty;
    }
}
