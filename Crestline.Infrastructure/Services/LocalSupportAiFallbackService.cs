using Crestline.Core.DTOs.Support;
using Crestline.Core.Enums;
using Crestline.Core.Formatting;
using Crestline.Core.Interfaces;

namespace Crestline.Infrastructure.Services;

public sealed class LocalSupportAiFallbackService : ISentimentAnalyzer, ITicketReasoningClient
{
    private static readonly string[] NegativeTerms =
    [
        "frustrated", "angry", "delay", "delayed", "waiting", "stall", "stuck",
        "pending", "problem", "issue", "broken", "unable", "failed", "still",
        "days ago", "days", "urgent", "unacceptable", "no response", "disappointed"
    ];

    private static readonly string[] PositiveTerms =
    [
        "thank", "thanks", "appreciate", "helpful", "great", "smooth", "clear",
        "pleased", "satisfied", "excellent", "happy", "glad"
    ];

    public Task<SentimentResult> AnalyzeAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        var lower = (text ?? string.Empty).ToLowerInvariant();
        var negHits = NegativeTerms.Count(term => lower.Contains(term, StringComparison.Ordinal));
        var posHits = PositiveTerms.Count(term => lower.Contains(term, StringComparison.Ordinal));

        if (negHits > 0 && posHits > 0)
        {
            return Task.FromResult(new SentimentResult(SentimentLabel.Mixed, 0.2800m, 0.3400m, 0.1400m, 0.2400m));
        }

        if (negHits >= 2)
        {
            var neg = Math.Min(0.8800m, 0.5800m + negHits * 0.0500m);
            var neu = decimal.Round(1m - neg - 0.0400m, 4);
            return Task.FromResult(new SentimentResult(SentimentLabel.Negative, 0.0200m, neg, neu, 0.0200m));
        }

        if (posHits >= 1 && negHits == 0)
        {
            return Task.FromResult(new SentimentResult(SentimentLabel.Positive, 0.7800m, 0.0200m, 0.1800m, 0.0200m));
        }

        if (negHits == 1)
        {
            return Task.FromResult(new SentimentResult(SentimentLabel.Mixed, 0.1200m, 0.3100m, 0.3900m, 0.1800m));
        }

        return Task.FromResult(new SentimentResult(SentimentLabel.Neutral, 0.1100m, 0.0900m, 0.7700m, 0.0300m));
    }

    public Task<TicketReasoningOutput> GenerateAsync(
        TicketReasoningInput input,
        CancellationToken cancellationToken = default)
    {
        var latestCustomerMsg = input.Messages
            .LastOrDefault(m => string.Equals(m.SenderRole, "Customer", StringComparison.OrdinalIgnoreCase))
            ?.Body ?? input.Subject;

        var shortSnippet = latestCustomerMsg.Length > 140
            ? $"{latestCustomerMsg[..140].TrimEnd()}..."
            : latestCustomerMsg;

        var amountNote = input.ApplicationRequestedAmount.HasValue
            ? $" for {InrFormatter.Format(input.ApplicationRequestedAmount.Value)}"
            : string.Empty;

        var appNote = string.IsNullOrWhiteSpace(input.ApplicationReferenceNumber)
            ? "No linked product application is attached."
            : $"Linked to application {input.ApplicationReferenceNumber} ({input.ApplicationProductName}{amountNote}, currently {input.ApplicationStatus}).";

        var summary =
            $"{input.CustomerName} opened {input.TicketNumber} under {input.Category} regarding \"{input.Subject}\". " +
            $"Customer KYC status is {input.CustomerKycStatus}. {appNote} Latest inquiry: \"{shortSnippet}\"";

        var draft = BuildDraft(input);
        var actions = BuildNextBestActions(input);

        return Task.FromResult(new TicketReasoningOutput(
            summary,
            draft,
            actions,
            "local-fallback"));
    }

    private static string BuildDraft(TicketReasoningInput input)
    {
        var firstName = input.CustomerName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault()
            ?? "Customer";

        var amountSuffix = input.ApplicationRequestedAmount.HasValue
            ? $" for {InrFormatter.Format(input.ApplicationRequestedAmount.Value)}"
            : string.Empty;

        var appRef = string.IsNullOrWhiteSpace(input.ApplicationReferenceNumber)
            ? "your Crestline INR banking inquiry"
            : $"application {input.ApplicationReferenceNumber} ({input.ApplicationProductName}{amountSuffix})";

        var kycClause = input.CustomerKycStatus == "Pending"
            ? "Your uploaded KYC documents are currently in our verification queue and are being reviewed in order of receipt."
            : $"Your current KYC status is recorded as {input.CustomerKycStatus}.";

        var productGuidance = string.Equals(input.Category, "ProductInquiry", StringComparison.OrdinalIgnoreCase)
            ? "For our 12-Month Fixed Deposit (7.10% p.a., minimum ₹10,000, such as ₹1,50,000), interest can be opted for quarterly payout or cumulative payout at maturity, and Core Savings earns 4.15% p.a. with ₹0 minimum balance. "
            : string.Empty;

        return input.Tone switch
        {
            ResponseTone.Concise =>
                $"Hello {firstName},\n\n" +
                $"Thank you for contacting Crestline Banking regarding {appRef}. {kycClause} {productGuidance}" +
                "We are reviewing your case details now and will post an update in your portal as soon as the review step finishes.\n\n" +
                "Regards,\nCrestline Support",

            ResponseTone.DeEscalation =>
                $"Hello {firstName},\n\n" +
                $"Thank you for bringing this to our attention, and we apologize for the delay and inconvenience regarding {appRef}. " +
                $"{kycClause} {productGuidance}I have prioritized a review of your case so we can confirm whether any additional documentation is needed and move your application review forward promptly without promising an unapproved outcome. " +
                "We will update you directly as soon as the underwriting check is complete.\n\n" +
                "Sincerely,\nCrestline Support",

            _ =>
                $"Hello {firstName},\n\n" +
                $"Thank you for reaching out to Crestline Banking regarding {input.Subject} ({input.TicketNumber}). " +
                $"I have checked {appRef}. {kycClause} {productGuidance}" +
                "Please let us know if you have any updated documents to share in the KYC Document Center while our team completes the review.\n\n" +
                "Best regards,\nCrestline Support"
        };
    }

    private static IReadOnlyList<NextBestActionDto> BuildNextBestActions(TicketReasoningInput input)
    {
        var actions = new List<NextBestActionDto>();

        if (input.CustomerKycStatus is "Pending" or "NotSubmitted")
        {
            actions.Add(new NextBestActionDto(
                "Verify customer KYC submissions",
                $"Customer KYC status is {input.CustomerKycStatus}; inspect uploaded identity documents before final credit decisioning.",
                "VerifyKyc",
                "High"));
        }

        if (!string.IsNullOrWhiteSpace(input.ApplicationReferenceNumber))
        {
            var amountSuffix = input.ApplicationRequestedAmount.HasValue
                ? $" ({InrFormatter.Format(input.ApplicationRequestedAmount.Value)})"
                : string.Empty;
            actions.Add(new NextBestActionDto(
                "Open underwriting review",
                $"Check underwriting notes and status history for {input.ApplicationReferenceNumber}{amountSuffix} ({input.ApplicationStatus}).",
                "ReviewApplication",
                input.Sentiment == SentimentLabel.Negative ? "High" : "Medium"));
        }

        if (input.Sentiment == SentimentLabel.Negative)
        {
            actions.Add(new NextBestActionDto(
                "Escalate ticket priority",
                "Negative sentiment detected due to verification wait time; mark case Urgent and alert underwriting.",
                "EscalatePriority",
                "High"));
        }

        actions.Add(new NextBestActionDto(
            "Mark waiting on customer or send update",
            "Share clear handling status with the customer without guaranteeing approval or disbursement.",
            "UpdateStatus",
            "Medium"));

        return actions.Take(4).ToList();
    }
}
