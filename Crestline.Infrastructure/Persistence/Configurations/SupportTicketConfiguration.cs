using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crestline.Infrastructure.Persistence.Configurations;

public sealed class SupportTicketConfiguration : IEntityTypeConfiguration<SupportTicket>
{
    public void Configure(EntityTypeBuilder<SupportTicket> builder)
    {
        builder.ToTable("support_tickets");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("id");

        builder.Property(t => t.TicketNumber)
            .HasColumnName("ticket_number")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(t => t.TicketNumber)
            .IsUnique()
            .HasDatabaseName("ix_support_tickets_ticket_number");

        builder.Property(t => t.CustomerUserId)
            .HasColumnName("customer_user_id")
            .IsRequired();

        builder.Property(t => t.AssignedAgentUserId)
            .HasColumnName("assigned_agent_user_id");

        builder.Property(t => t.ProductApplicationId)
            .HasColumnName("product_application_id");

        builder.Property(t => t.Subject)
            .HasColumnName("subject")
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(t => t.Category)
            .HasColumnName("category")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(t => t.Priority)
            .HasColumnName("priority")
            .HasConversion<string>()
            .HasMaxLength(24)
            .HasDefaultValue(TicketPriority.Normal)
            .IsRequired();

        builder.Property(t => t.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32)
            .HasDefaultValue(TicketStatus.Open)
            .IsRequired();

        builder.Property(t => t.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(t => t.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.HasIndex(t => new { t.Status, t.Priority, t.UpdatedAt })
            .HasDatabaseName("ix_support_tickets_status_priority_updated_at");

        builder.HasOne(t => t.CustomerUser)
            .WithMany()
            .HasForeignKey(t => t.CustomerUserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(t => t.AssignedAgentUser)
            .WithMany()
            .HasForeignKey(t => t.AssignedAgentUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(t => t.ProductApplication)
            .WithMany()
            .HasForeignKey(t => t.ProductApplicationId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
