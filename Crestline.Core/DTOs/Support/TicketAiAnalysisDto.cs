namespace Crestline.Core.DTOs.Support;

public sealed record TicketAiAnalysisDto(
    Guid Id,
    string Summary,
    string Sentiment,
    decimal PositiveScore,
    decimal NegativeScore,
    decimal NeutralScore,
    decimal MixedScore,
    string SuggestedResponse,
    string ResponseTone,
    IReadOnlyList<NextBestActionDto> NextBestActions,
    string ModelProvider,
    DateTime AnalyzedAt
);
