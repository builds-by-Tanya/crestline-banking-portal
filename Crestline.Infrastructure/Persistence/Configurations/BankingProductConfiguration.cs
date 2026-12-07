using Crestline.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crestline.Infrastructure.Persistence.Configurations;

public sealed class BankingProductConfiguration : IEntityTypeConfiguration<BankingProduct>
{
    public void Configure(EntityTypeBuilder<BankingProduct> builder)
    {
        builder.ToTable("banking_products");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id");

        builder.Property(p => p.Code)
            .HasColumnName("code")
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(p => p.Code)
            .IsUnique()
            .HasDatabaseName("ix_banking_products_code");

        builder.Property(p => p.Name)
            .HasColumnName("name")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(p => p.Category)
            .HasColumnName("category")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(p => p.Description)
            .HasColumnName("description")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(p => p.InterestRateApr)
            .HasColumnName("interest_rate_apr")
            .HasPrecision(5, 2)
            .IsRequired();

        builder.Property(p => p.MinAnnualIncome)
            .HasColumnName("min_annual_income")
            .HasPrecision(14, 2)
            .IsRequired();

        builder.Property(p => p.EligibilityNotes)
            .HasColumnName("eligibility_notes")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(p => p.RequiresRequestedAmount)
            .HasColumnName("requires_requested_amount")
            .IsRequired();

        builder.Property(p => p.IsActive)
            .HasColumnName("is_active")
            .HasDefaultValue(true)
            .IsRequired();
    }
}
