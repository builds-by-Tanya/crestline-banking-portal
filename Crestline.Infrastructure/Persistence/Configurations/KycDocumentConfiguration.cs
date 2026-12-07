using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Crestline.Infrastructure.Persistence.Configurations;

public sealed class KycDocumentConfiguration : IEntityTypeConfiguration<KycDocument>
{
    public void Configure(EntityTypeBuilder<KycDocument> builder)
    {
        builder.ToTable("kyc_documents");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("id");

        builder.Property(d => d.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(d => d.ProductApplicationId)
            .HasColumnName("product_application_id");

        builder.Property(d => d.DocumentType)
            .HasColumnName("document_type")
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(d => d.OriginalFileName)
            .HasColumnName("original_file_name")
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(d => d.ContentType)
            .HasColumnName("content_type")
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(d => d.FileSizeBytes)
            .HasColumnName("file_size_bytes")
            .IsRequired();

        builder.Property(d => d.S3BucketName)
            .HasColumnName("s3_bucket_name")
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(d => d.S3ObjectKey)
            .HasColumnName("s3_object_key")
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(d => d.Status)
            .HasColumnName("status")
            .HasConversion<string>()
            .HasMaxLength(32)
            .HasDefaultValue(KycStatus.Pending)
            .IsRequired();

        builder.Property(d => d.UploadedAt)
            .HasColumnName("uploaded_at")
            .IsRequired();

        builder.HasOne(d => d.User)
            .WithMany(u => u.KycDocuments)
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.ProductApplication)
            .WithMany(a => a.KycDocuments)
            .HasForeignKey(d => d.ProductApplicationId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
