using Crestline.Core.Enums;
using Crestline.Core.Interfaces;
using VaderSharp2;

namespace Crestline.Infrastructure.Services;

public sealed class VaderSentimentAnalyzer : ISentimentAnalyzer
{
    private static readonly SentimentIntensityAnalyzer Analyzer = new();

    public Task<SentimentResult> AnalyzeAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Task.FromResult(new SentimentResult(
                SentimentLabel.Neutral,
                0.0m,
                0.0m,
                1.0m,
                0.0m));
        }

        var trimmed = TruncateToLength(text, 8000);
        var polarity = Analyzer.PolarityScores(trimmed);

        var rawPos = Math.Max(0d, polarity.Positive);
        var rawNeg = Math.Max(0d, polarity.Negative);
        var rawNeu = Math.Max(0d, polarity.Neutral);

        SentimentLabel label;
        double mixedWeight = 0d;

        if (rawPos >= 0.10d &&
            rawNeg >= 0.10d &&
            (Math.Abs(polarity.Compound) < 0.70d || Math.Min(rawPos, rawNeg) >= 0.35d * Math.Max(rawPos, rawNeg)))
        {
            label = SentimentLabel.Mixed;
            mixedWeight = Math.Min(rawPos, rawNeg) * 2.0d;
        }
        else if (polarity.Compound >= 0.15d)
        {
            label = SentimentLabel.Positive;
        }
        else if (polarity.Compound <= -0.15d)
        {
            label = SentimentLabel.Negative;
        }
        else
        {
            label = SentimentLabel.Neutral;
        }

        var sum = rawPos + rawNeg + rawNeu + mixedWeight;
        if (sum <= 0d)
        {
            return Task.FromResult(new SentimentResult(
                SentimentLabel.Neutral,
                0.0m,
                0.0m,
                1.0m,
                0.0m));
        }

        var posScore = Math.Round((decimal)(rawPos / sum), 4);
        var negScore = Math.Round((decimal)(rawNeg / sum), 4);
        var neuScore = Math.Round((decimal)(rawNeu / sum), 4);
        var mixScore = Math.Round((decimal)(mixedWeight / sum), 4);

        return Task.FromResult(new SentimentResult(
            label,
            posScore,
            negScore,
            neuScore,
            mixScore));
    }

    internal static string TruncateToLength(string text, int maxChars)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxChars)
            return text;

        return text[..maxChars];
    }
}
