using Crestline.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crestline.Infrastructure.Persistence.Configurations;

public sealed class TicketAiAnalysisConfiguration : IEntityTypeConfiguration<TicketAiAnalysis>
{
    public void Configure(EntityTypeBuilder<TicketAiAnalysis> builder)
    {
        builder.ToTable("ticket_ai_analyses");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id");

        builder.Property(a => a.SupportTicketId)
            .HasColumnName("support_ticket_id")
            .IsRequired();

        builder.HasIndex(a => a.SupportTicketId)
            .IsUnique()
            .HasDatabaseName("ix_ticket_ai_analyses_ticket_id");

        builder.Property(a => a.Summary)
            .HasColumnName("summary")
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(a => a.Sentiment)
            .HasColumnName("sentiment")
            .HasConversion<string>()
            .HasMaxLength(24)
            .IsRequired();

        builder.Property(a => a.SentimentPositiveScore)
            .HasColumnName("sentiment_positive_score")
            .HasPrecision(5, 4)
            .IsRequired();

        builder.Property(a => a.SentimentNegativeScore)
            .HasColumnName("sentiment_negative_score")
            .HasPrecision(5, 4)
            .IsRequired();

        builder.Property(a => a.SentimentNeutralScore)
            .HasColumnName("sentiment_neutral_score")
            .HasPrecision(5, 4)
            .IsRequired();

        builder.Property(a => a.SentimentMixedScore)
            .HasColumnName("sentiment_mixed_score")
            .HasPrecision(5, 4)
            .IsRequired();

        builder.Property(a => a.SuggestedResponse)
            .HasColumnName("suggested_response")
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(a => a.ResponseTone)
            .HasColumnName("response_tone")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(a => a.NextBestActionsJson)
            .HasColumnName("next_best_actions_json")
            .IsRequired();

        builder.Property(a => a.ModelProvider)
            .HasColumnName("model_provider")
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(a => a.AnalyzedAt)
            .HasColumnName("analyzed_at")
            .IsRequired();

        builder.HasOne(a => a.SupportTicket)
            .WithOne(t => t.AiAnalysis)
            .HasForeignKey<TicketAiAnalysis>(a => a.SupportTicketId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
