using System.Text;
using Amazon.Comprehend;
using Amazon.Comprehend.Model;
using Crestline.Core.Enums;
using Crestline.Core.Interfaces;

namespace Crestline.Infrastructure.Services;

public sealed class ComprehendSentimentAnalyzer(IAmazonComprehend comprehendClient) : ISentimentAnalyzer
{
    private const int MaxUtf8Bytes = 4900;

    public async Task<SentimentResult> AnalyzeAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        var input = TruncateToUtf8Limit(text, MaxUtf8Bytes);
        if (string.IsNullOrWhiteSpace(input))
        {
            return new SentimentResult(SentimentLabel.Neutral, 0m, 0m, 1m, 0m);
        }

        var response = await comprehendClient.DetectSentimentAsync(
            new DetectSentimentRequest
            {
                Text = input,
                LanguageCode = LanguageCode.En
            },
            cancellationToken);

        var label = MapSentiment(response.Sentiment);
        var scores = response.SentimentScore;

        return new SentimentResult(
            label,
            decimal.Round((decimal)(scores?.Positive ?? 0f), 4),
            decimal.Round((decimal)(scores?.Negative ?? 0f), 4),
            decimal.Round((decimal)(scores?.Neutral ?? 0f), 4),
            decimal.Round((decimal)(scores?.Mixed ?? 0f), 4));
    }

    private static SentimentLabel MapSentiment(SentimentType? type)
    {
        if (type == SentimentType.POSITIVE) return SentimentLabel.Positive;
        if (type == SentimentType.NEGATIVE) return SentimentLabel.Negative;
        if (type == SentimentType.MIXED) return SentimentLabel.Mixed;
        return SentimentLabel.Neutral;
    }

    internal static string TruncateToUtf8Limit(string text, int maxBytes)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var trimmed = text.Trim();
        if (Encoding.UTF8.GetByteCount(trimmed) <= maxBytes) return trimmed;

        var builder = new StringBuilder();
        var currentBytes = 0;
        foreach (var rune in trimmed.EnumerateRunes())
        {
            var runeBytes = rune.Utf8SequenceLength;
            if (currentBytes + runeBytes > maxBytes)
                break;
            builder.Append(rune.ToString());
            currentBytes += runeBytes;
        }
        return builder.ToString();
    }
}
