using Crestline.Core.Enums;

namespace Crestline.Core.Interfaces;

public sealed record SentimentResult(
    SentimentLabel Label,
    decimal PositiveScore,
    decimal NegativeScore,
    decimal NeutralScore,
    decimal MixedScore
);

public interface ISentimentAnalyzer
{
    Task<SentimentResult> AnalyzeAsync(
        string text,
        CancellationToken cancellationToken = default);
}
