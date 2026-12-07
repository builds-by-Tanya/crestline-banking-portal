using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crestline.Infrastructure.Persistence.Configurations;

public sealed class ProductApplicationConfiguration : IEntityTypeConfiguration<ProductApplication>
{
    public void Configure(EntityTypeBuilder<ProductApplication> builder)
    {
        builder.ToTable("product_applications");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id");

        builder.Property(a => a.ReferenceNumber)
            .HasColumnName("reference_number")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(a => a.ReferenceNumber)
            .IsUnique()
            .HasDatabaseName("ix_product_applications_reference_number");

        builder.Property(a => a.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(a => a.BankingProductId)
            .HasColumnName("banking_product_id")
            .IsRequired();

        builder.Property(a => a.RequestedAmount)
            .HasColumnName("requested_amount")
            .HasPrecision(14, 2);

        builder.Property(a => a.Purpose)
            .HasColumnName("purpose")
            .HasMaxLength(500);

        builder.Property(a => a.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32)
            .HasDefaultValue(ApplicationStatus.Submitted)
            .IsRequired();

        builder.Property(a => a.DecisionNotes)
            .HasColumnName("decision_notes")
            .HasMaxLength(1000);

        builder.Property(a => a.ReviewedByUserId)
            .HasColumnName("reviewed_by_user_id");

        builder.Property(a => a.ReviewedAt)
            .HasColumnName("reviewed_at");

        builder.Property(a => a.SubmittedAt)
            .HasColumnName("submitted_at")
            .IsRequired();

        builder.Property(a => a.UpdatedAt)
            .HasColumnName("updated_at")
            .IsRequired();

        builder.HasOne(a => a.User)
            .WithMany(u => u.Applications)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.BankingProduct)
            .WithMany(p => p.Applications)
            .HasForeignKey(a => a.BankingProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
