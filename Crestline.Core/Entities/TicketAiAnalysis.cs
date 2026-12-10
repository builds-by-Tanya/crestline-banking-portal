using Crestline.Core.Enums;

namespace Crestline.Core.Entities;

public sealed class TicketAiAnalysis
{
    public Guid Id { get; set; }
    public Guid SupportTicketId { get; set; }
    public string Summary { get; set; } = string.Empty;
    public SentimentLabel Sentiment { get; set; } = SentimentLabel.Neutral;
    public decimal SentimentPositiveScore { get; set; }
    public decimal SentimentNegativeScore { get; set; }
    public decimal SentimentNeutralScore { get; set; }
    public decimal SentimentMixedScore { get; set; }
    public string SuggestedResponse { get; set; } = string.Empty;
    public string ResponseTone { get; set; } = "Standard";
    public string NextBestActionsJson { get; set; } = "[]";
    public string ModelProvider { get; set; } = string.Empty;
    public DateTime AnalyzedAt { get; set; }

    public SupportTicket SupportTicket { get; set; } = null!;
}
