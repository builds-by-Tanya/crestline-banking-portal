using Crestline.Core.DTOs.Support;
using Crestline.Core.Enums;

namespace Crestline.Core.Interfaces;

public sealed record TicketMessageContext(
    string SenderRole,
    string Body,
    DateTime CreatedAt
);

public sealed record TicketReasoningInput(
    string TicketNumber,
    string Subject,
    string Category,
    string CustomerName,
    string CustomerKycStatus,
    string? ApplicationReferenceNumber,
    string? ApplicationProductName,
    string? ApplicationStatus,
    SentimentLabel Sentiment,
    ResponseTone Tone,
    IReadOnlyList<TicketMessageContext> Messages,
    decimal? ApplicationRequestedAmount = null
);

public sealed record TicketReasoningOutput(
    string Summary,
    string SuggestedResponse,
    IReadOnlyList<NextBestActionDto> NextBestActions,
    string ModelProvider
);

public interface ITicketReasoningClient
{
    Task<TicketReasoningOutput> GenerateAsync(
        TicketReasoningInput input,
        CancellationToken cancellationToken = default);
}
