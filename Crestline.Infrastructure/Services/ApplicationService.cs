using System.Security.Cryptography;
using Crestline.Core.DTOs.Applications;
using Crestline.Core.DTOs.Kyc;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Formatting;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crestline.Infrastructure.Services;

public sealed class ApplicationService(AppDbContext dbContext) : IApplicationService
{
    public async Task<ProductApplicationDto> CreateApplicationAsync(
        Guid userId,
        CreateApplicationRequest request,
        CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.CustomerProfiles
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UserId == userId, cancellationToken);

        if (profile is null)
            throw new NotFoundException("Customer profile was not found.");

        if (string.IsNullOrWhiteSpace(profile.AddressLine1) ||
            profile.DateOfBirth is null ||
            string.IsNullOrWhiteSpace(profile.PhoneNumber))
        {
            throw new DomainValidationException(
                "Complete your residential address, date of birth, and phone number in your profile before applying.",
                new Dictionary<string, string[]>
                {
                    ["Profile"] = ["AddressLine1, DateOfBirth, and PhoneNumber are required before submitting an application."]
                });
        }

        var product = await dbContext.BankingProducts
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.BankingProductId && p.IsActive, cancellationToken);

        if (product is null)
            throw new NotFoundException("Selected banking product was not found or is inactive.");

        var errors = new Dictionary<string, string[]>();
        decimal? requestedAmount = null;

        if (product.RequiresRequestedAmount)
        {
            if (request.RequestedAmount is null || request.RequestedAmount <= 0)
            {
                errors["RequestedAmount"] = ["Requested amount must be greater than ₹0 for this product."];
            }
            else if (request.RequestedAmount > 50_000_000m)
            {
                errors["RequestedAmount"] = ["Requested amount cannot exceed ₹5,00,00,000 for online retail applications."];
            }
            else
            {
                requestedAmount = decimal.Round(request.RequestedAmount.Value, 2);
            }
        }
        else if (request.RequestedAmount is < 0)
        {
            errors["RequestedAmount"] = ["Requested amount (INR) cannot be negative."];
        }

        var purpose = string.IsNullOrWhiteSpace(request.Purpose) ? null : request.Purpose.Trim();
        if (purpose is { Length: > 500 })
            errors["Purpose"] = ["Purpose cannot exceed 500 characters."];

        if (errors.Count > 0)
            throw new DomainValidationException("Application validation failed.", errors);

        var referenceNumber = await GenerateUniqueReferenceAsync(cancellationToken);
        var now = DateTime.UtcNow;

        var application = new ProductApplication
        {
            Id = Guid.NewGuid(),
            ReferenceNumber = referenceNumber,
            UserId = userId,
            BankingProductId = product.Id,
            RequestedAmount = requestedAmount,
            Purpose = purpose,
            Status = ApplicationStatus.Submitted,
            SubmittedAt = now,
            UpdatedAt = now
        };

        dbContext.ProductApplications.Add(application);
        dbContext.ApplicationStatusHistory.Add(new ApplicationStatusHistory
        {
            Id = Guid.NewGuid(),
            ProductApplicationId = application.Id,
            FromStatus = null,
            ToStatus = ApplicationStatus.Submitted,
            ChangedByUserId = userId,
            ChangedByRole = UserRole.Customer.ToString(),
            Notes = "Application submitted by customer.",
            ChangedAt = now
        });

        var submittedAmountText = requestedAmount.HasValue
            ? $" ({InrFormatter.Format(requestedAmount.Value)})"
            : string.Empty;

        dbContext.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ProductApplicationId = application.Id,
            Type = NotificationType.ApplicationSubmitted,
            Title = $"Application {referenceNumber} submitted",
            Message = $"Your application for {product.Name}{submittedAmountText} has been received and queued for review.",
            IsRead = false,
            EmailDeliveryStatus = EmailDeliveryStatus.NotAttempted,
            CreatedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new ProductApplicationDto(
            application.Id,
            application.ReferenceNumber,
            application.UserId,
            product.Id,
            product.Code,
            product.Name,
            product.Category.ToString(),
            application.RequestedAmount,
            application.Purpose,
            application.Status.ToString(),
            0,
            application.SubmittedAt,
            application.UpdatedAt);
    }

    public async Task<IReadOnlyList<ProductApplicationDto>> GetUserApplicationsAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.ProductApplications
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.SubmittedAt)
            .Select(a => new ProductApplicationDto(
                a.Id,
                a.ReferenceNumber,
                a.UserId,
                a.BankingProductId,
                a.BankingProduct.Code,
                a.BankingProduct.Name,
                a.BankingProduct.Category.ToString(),
                a.RequestedAmount,
                a.Purpose,
                a.Status.ToString(),
                a.KycDocuments.Count,
                a.SubmittedAt,
                a.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductApplicationDetailDto> GetApplicationByIdAsync(
        Guid applicationId,
        Guid requesterUserId,
        UserRole requesterRole,
        CancellationToken cancellationToken = default)
    {
        var application = await dbContext.ProductApplications
            .AsNoTracking()
            .Include(a => a.BankingProduct)
            .Include(a => a.StatusHistory)
            .Include(a => a.KycDocuments)
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken);

        if (application is null)
            throw new NotFoundException("Product application was not found.");

        if (application.UserId != requesterUserId &&
            requesterRole is not (UserRole.Admin or UserRole.SupportAgent))
        {
            throw new ForbiddenException("You do not have access to this application.");
        }

        return ToDetailDto(application);
    }

    internal static ProductApplicationDetailDto ToDetailDto(ProductApplication application)
    {
        var history = application.StatusHistory
            .OrderBy(h => h.ChangedAt)
            .Select(h => new ApplicationStatusHistoryDto(
                h.Id,
                h.FromStatus?.ToString(),
                h.ToStatus.ToString(),
                h.ChangedByUserId,
                h.ChangedByRole,
                h.Notes,
                h.ChangedAt))
            .ToList();

        var docs = application.KycDocuments
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new KycDocumentDto(
                d.Id,
                d.ProductApplicationId,
                application.ReferenceNumber,
                d.DocumentType.ToString(),
                d.OriginalFileName,
                d.ContentType,
                d.FileSizeBytes,
                d.Status.ToString(),
                d.UploadedAt))
            .ToList();

        return new ProductApplicationDetailDto(
            application.Id,
            application.ReferenceNumber,
            application.UserId,
            application.BankingProductId,
            application.BankingProduct.Code,
            application.BankingProduct.Name,
            application.BankingProduct.Category.ToString(),
            application.RequestedAmount,
            application.Purpose,
            application.Status.ToString(),
            application.DecisionNotes,
            application.ReviewedAt,
            application.SubmittedAt,
            application.UpdatedAt,
            history,
            docs);
    }

    private async Task<string> GenerateUniqueReferenceAsync(CancellationToken cancellationToken)
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var year = DateTime.UtcNow.Year;

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var suffix = RandomNumberGenerator.GetString(chars, 5);
            var candidate = $"CRB-{year}-{suffix}";
            var exists = await dbContext.ProductApplications
                .AsNoTracking()
                .AnyAsync(a => a.ReferenceNumber == candidate, cancellationToken);

            if (!exists)
                return candidate;
        }

        return $"CRB-{year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
    }
}
