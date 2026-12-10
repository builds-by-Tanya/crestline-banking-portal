using Crestline.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crestline.Infrastructure.Persistence.Configurations;

public sealed class TicketMessageConfiguration : IEntityTypeConfiguration<TicketMessage>
{
    public void Configure(EntityTypeBuilder<TicketMessage> builder)
    {
        builder.ToTable("ticket_messages");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).HasColumnName("id");

        builder.Property(m => m.SupportTicketId)
            .HasColumnName("support_ticket_id")
            .IsRequired();

        builder.Property(m => m.SenderUserId)
            .HasColumnName("sender_user_id")
            .IsRequired();

        builder.Property(m => m.SenderRole)
            .HasColumnName("sender_role")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(m => m.Body)
            .HasColumnName("body")
            .HasMaxLength(4000)
            .IsRequired();

        builder.Property(m => m.IsInternalNote)
            .HasColumnName("is_internal_note")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(m => m.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(m => new { m.SupportTicketId, m.CreatedAt })
            .HasDatabaseName("ix_ticket_messages_ticket_created_at");

        builder.HasOne(m => m.SupportTicket)
            .WithMany(t => t.Messages)
            .HasForeignKey(m => m.SupportTicketId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.SenderUser)
            .WithMany()
            .HasForeignKey(m => m.SenderUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
