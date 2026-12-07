using Crestline.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crestline.Infrastructure.Persistence.Configurations;

public sealed class ApplicationStatusHistoryConfiguration : IEntityTypeConfiguration<ApplicationStatusHistory>
{
    public void Configure(EntityTypeBuilder<ApplicationStatusHistory> builder)
    {
        builder.ToTable("application_status_history");

        builder.HasKey(h => h.Id);
        builder.Property(h => h.Id).HasColumnName("id");

        builder.Property(h => h.ProductApplicationId)
            .HasColumnName("product_application_id")
            .IsRequired();

        builder.Property(h => h.FromStatus)
            .HasColumnName("from_status")
            .HasConversion<string>()
            .HasMaxLength(32);

        builder.Property(h => h.ToStatus)
            .HasColumnName("to_status")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(h => h.ChangedByUserId)
            .HasColumnName("changed_by_user_id")
            .IsRequired();

        builder.Property(h => h.ChangedByRole)
            .HasColumnName("changed_by_role")
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(h => h.Notes)
            .HasColumnName("notes")
            .HasMaxLength(1000);

        builder.Property(h => h.ChangedAt)
            .HasColumnName("changed_at")
            .IsRequired();

        builder.HasIndex(h => new { h.ProductApplicationId, h.ChangedAt })
            .HasDatabaseName("ix_application_status_history_app_changed_at");

        builder.HasOne(h => h.ProductApplication)
            .WithMany(a => a.StatusHistory)
            .HasForeignKey(h => h.ProductApplicationId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
