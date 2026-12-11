using Crestline.Core.DTOs.Applications;
using Crestline.Core.DTOs.Kyc;
using Crestline.Core.DTOs.Profile;
using Crestline.Core.DTOs.Review;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Formatting;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crestline.Infrastructure.Services;

public sealed class ApplicationReviewService(
    AppDbContext dbContext,
    IExternalNotificationSender externalNotificationSender) : IApplicationReviewService
{
    public async Task<IReadOnlyList<ReviewApplicationListItemDto>> GetApplicationsAsync(
        ApplicationStatus? status = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.ProductApplications
            .AsNoTracking()
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(a => a.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(a =>
                EF.Functions.ILike(a.ReferenceNumber, term) ||
                EF.Functions.ILike(a.User.Email, term) ||
                (a.User.Profile != null &&
                 (EF.Functions.ILike(a.User.Profile.FirstName, term) ||
                  EF.Functions.ILike(a.User.Profile.LastName, term))));
        }

        return await query
            .OrderByDescending(a => a.SubmittedAt)
            .Select(a => new ReviewApplicationListItemDto(
                a.Id,
                a.ReferenceNumber,
                a.UserId,
                a.User.Profile != null
                    ? (a.User.Profile.FirstName + " " + a.User.Profile.LastName).Trim()
                    : a.User.Email,
                a.User.Email,
                a.BankingProduct.Code,
                a.BankingProduct.Name,
                a.BankingProduct.Category.ToString(),
                a.RequestedAmount,
                a.Status.ToString(),
                a.User.Profile != null ? a.User.Profile.KycStatus.ToString() : KycStatus.NotSubmitted.ToString(),
                a.KycDocuments.Count,
                a.SubmittedAt,
                a.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<ReviewApplicationDetailDto> GetApplicationDetailAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default)
    {
        var app = await dbContext.ProductApplications
            .AsNoTracking()
            .Include(a => a.BankingProduct)
            .Include(a => a.User)
                .ThenInclude(u => u.Profile)
            .Include(a => a.StatusHistory)
            .Include(a => a.KycDocuments)
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken);

        if (app is null)
            throw new NotFoundException("Product application was not found.");

        if (app.User.Profile is null)
            throw new NotFoundException("Customer profile was not found.");

        var allCustomerDocs = await dbContext.KycDocuments
            .AsNoTracking()
            .Where(d => d.UserId == app.UserId)
            .OrderByDescending(d => d.UploadedAt)
            .Select(d => new KycDocumentDto(
                d.Id,
                d.ProductApplicationId,
                d.ProductApplication != null ? d.ProductApplication.ReferenceNumber : null,
                d.DocumentType.ToString(),
                d.OriginalFileName,
                d.ContentType,
                d.FileSizeBytes,
                d.Status.ToString(),
                d.UploadedAt))
            .ToListAsync(cancellationToken);

        var detailDto = ApplicationService.ToDetailDto(app);
        var profile = app.User.Profile;
        var profileDto = new CustomerProfileDto(
            profile.Id,
            profile.UserId,
            app.User.Email,
            profile.FirstName,
            profile.LastName,
            profile.PhoneNumber,
            profile.DateOfBirth,
            profile.AddressLine1,
            profile.City,
            profile.State,
            profile.PostalCode,
            profile.EmploymentStatus,
            profile.AnnualIncome,
            profile.KycStatus.ToString(),
            profile.UpdatedAt);

        return new ReviewApplicationDetailDto(detailDto, profileDto, allCustomerDocs);
    }

    public async Task<ReviewDecisionResultDto> UpdateApplicationStatusAsync(
        Guid applicationId,
        Guid reviewerUserId,
        UserRole reviewerRole,
        UpdateApplicationStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<ApplicationStatus>(request.Status?.Trim(), ignoreCase: true, out var targetStatus) ||
            !Enum.IsDefined(targetStatus))
        {
            throw new DomainValidationException(
                "Invalid target application status.",
                new Dictionary<string, string[]>
                {
                    ["Status"] = ["Allowed values: UnderReview, Approved, Rejected."]
                });
        }

        var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        if (notes is { Length: > 1000 })
        {
            throw new DomainValidationException(
                "Decision notes cannot exceed 1000 characters.",
                new Dictionary<string, string[]>
                {
                    ["Notes"] = ["Maximum length is 1000 characters."]
                });
        }

        if (targetStatus == ApplicationStatus.Rejected && string.IsNullOrWhiteSpace(notes))
        {
            throw new DomainValidationException(
                "Rejection notes are required when rejecting an application.",
                new Dictionary<string, string[]>
                {
                    ["Notes"] = ["Provide a clear reason when rejecting an application."]
                });
        }

        var app = await dbContext.ProductApplications
            .Include(a => a.BankingProduct)
            .Include(a => a.User)
                .ThenInclude(u => u.Profile)
            .Include(a => a.StatusHistory)
            .Include(a => a.KycDocuments)
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken);

        if (app is null)
            throw new NotFoundException("Product application was not found.");

        if (!IsValidTransition(app.Status, targetStatus))
        {
            throw new DomainValidationException(
                $"Cannot transition application from {app.Status} to {targetStatus}.",
                new Dictionary<string, string[]>
                {
                    ["Status"] = [$"Transition {app.Status} -> {targetStatus} is not permitted."]
                });
        }

        var previousStatus = app.Status;
        var now = DateTime.UtcNow;

        app.Status = targetStatus;
        app.UpdatedAt = now;

        if (targetStatus is ApplicationStatus.Approved or ApplicationStatus.Rejected)
        {
            app.DecisionNotes = notes;
            app.ReviewedByUserId = reviewerUserId;
            app.ReviewedAt = now;
        }

        var historyEntry = new ApplicationStatusHistory
        {
            Id = Guid.NewGuid(),
            ProductApplicationId = app.Id,
            FromStatus = previousStatus,
            ToStatus = targetStatus,
            ChangedByUserId = reviewerUserId,
            ChangedByRole = reviewerRole.ToString(),
            Notes = notes,
            ChangedAt = now
        };

        dbContext.ApplicationStatusHistory.Add(historyEntry);
        await dbContext.SaveChangesAsync(cancellationToken);

        var deliveryStatus = EmailDeliveryStatus.NotAttempted;
        if (targetStatus is ApplicationStatus.Approved or ApplicationStatus.Rejected)
        {
            var recipientName = app.User.Profile is not null
                ? $"{app.User.Profile.FirstName} {app.User.Profile.LastName}".Trim()
                : app.User.Email;

            try
            {
                deliveryStatus = await externalNotificationSender.SendApplicationDecisionAsync(
                    new DecisionEmailPayload(
                        app.User.Email,
                        string.IsNullOrWhiteSpace(recipientName) ? app.User.Email : recipientName,
                        app.ReferenceNumber,
                        app.BankingProduct.Name,
                        targetStatus,
                        notes,
                        app.RequestedAmount),
                    cancellationToken);
            }
            catch
            {
                deliveryStatus = EmailDeliveryStatus.Failed;
            }
        }

        var (notifType, notifTitle, notifMessage) = BuildDecisionNotification(app, targetStatus, notes);
        dbContext.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = app.UserId,
            ProductApplicationId = app.Id,
            Type = notifType,
            Title = notifTitle,
            Message = notifMessage,
            IsRead = false,
            EmailDeliveryStatus = deliveryStatus,
            CreatedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new ReviewDecisionResultDto(
            ApplicationService.ToDetailDto(app),
            deliveryStatus.ToString());
    }

    public async Task<KycDocumentDto> ReviewKycDocumentAsync(
        Guid documentId,
        Guid reviewerUserId,
        ReviewKycDocumentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<KycStatus>(request.Status?.Trim(), ignoreCase: true, out var targetStatus) ||
            targetStatus is not (KycStatus.Verified or KycStatus.Rejected))
        {
            throw new DomainValidationException(
                "KYC document review status must be Verified or Rejected.",
                new Dictionary<string, string[]>
                {
                    ["Status"] = ["Allowed values: Verified, Rejected."]
                });
        }

        var document = await dbContext.KycDocuments
            .Include(d => d.ProductApplication)
            .FirstOrDefaultAsync(d => d.Id == documentId, cancellationToken);

        if (document is null)
            throw new NotFoundException("KYC document was not found.");

        document.Status = targetStatus;

        var customerDocs = await dbContext.KycDocuments
            .Where(d => d.UserId == document.UserId)
            .OrderByDescending(d => d.UploadedAt)
            .ToListAsync(cancellationToken);

        var profile = await dbContext.CustomerProfiles
            .FirstOrDefaultAsync(p => p.UserId == document.UserId, cancellationToken);

        if (profile is not null)
        {
            var latestDoc = customerDocs.FirstOrDefault();
            if (latestDoc is not null && latestDoc.Status == KycStatus.Rejected)
            {
                profile.KycStatus = KycStatus.Rejected;
            }
            else if (customerDocs.Any(d => d.Status == KycStatus.Verified) &&
                     customerDocs.All(d => d.Status != KycStatus.Rejected))
            {
                profile.KycStatus = KycStatus.Verified;
            }
            else
            {
                profile.KycStatus = KycStatus.Pending;
            }

            profile.UpdatedAt = DateTimeOffset.UtcNow;
        }

        var notesSuffix = string.IsNullOrWhiteSpace(request.Notes)
            ? string.Empty
            : $" Notes: {request.Notes.Trim()}";

        dbContext.Notifications.Add(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = document.UserId,
            ProductApplicationId = document.ProductApplicationId,
            Type = NotificationType.KycStatusUpdated,
            Title = $"KYC document {targetStatus.ToString().ToLowerInvariant()}",
            Message = $"{document.OriginalFileName} ({document.DocumentType}) was marked {targetStatus}.{notesSuffix}",
            IsRead = false,
            EmailDeliveryStatus = EmailDeliveryStatus.NotAttempted,
            CreatedAt = DateTime.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new KycDocumentDto(
            document.Id,
            document.ProductApplicationId,
            document.ProductApplication?.ReferenceNumber,
            document.DocumentType.ToString(),
            document.OriginalFileName,
            document.ContentType,
            document.FileSizeBytes,
            document.Status.ToString(),
            document.UploadedAt);
    }

    private static bool IsValidTransition(ApplicationStatus from, ApplicationStatus to) =>
        from switch
        {
            ApplicationStatus.Submitted => to is ApplicationStatus.UnderReview or ApplicationStatus.Approved or ApplicationStatus.Rejected,
            ApplicationStatus.UnderReview => to is ApplicationStatus.Approved or ApplicationStatus.Rejected,
            _ => false
        };

    private static (NotificationType Type, string Title, string Message) BuildDecisionNotification(
        ProductApplication app,
        ApplicationStatus status,
        string? notes)
    {
        var amountPart = app.RequestedAmount.HasValue
            ? $" ({InrFormatter.Format(app.RequestedAmount.Value)})"
            : string.Empty;
        var noteText = string.IsNullOrWhiteSpace(notes) ? string.Empty : $" Notes: {notes}";
        return status switch
        {
            ApplicationStatus.UnderReview => (
                NotificationType.ApplicationUnderReview,
                $"Application {app.ReferenceNumber} under review",
                $"Your application for {app.BankingProduct.Name}{amountPart} is now under review.{noteText}"),
            ApplicationStatus.Approved => (
                NotificationType.ApplicationApproved,
                $"Application {app.ReferenceNumber} approved",
                $"Your application for {app.BankingProduct.Name}{amountPart} has been approved.{noteText}"),
            ApplicationStatus.Rejected => (
                NotificationType.ApplicationRejected,
                $"Application {app.ReferenceNumber} declined",
                $"Your application for {app.BankingProduct.Name}{amountPart} was declined.{noteText}"),
            _ => (
                NotificationType.ApplicationSubmitted,
                $"Application {app.ReferenceNumber} updated",
                $"Your application status changed to {status}.")
        };
    }
}
