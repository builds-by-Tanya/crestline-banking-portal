using Crestline.Core.DTOs.Kyc;
using Crestline.Core.DTOs.Review;
using Crestline.Core.Enums;

namespace Crestline.Core.Interfaces;

public interface IApplicationReviewService
{
    Task<IReadOnlyList<ReviewApplicationListItemDto>> GetApplicationsAsync(
        ApplicationStatus? status = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<ReviewApplicationDetailDto> GetApplicationDetailAsync(
        Guid applicationId,
        CancellationToken cancellationToken = default);

    Task<ReviewDecisionResultDto> UpdateApplicationStatusAsync(
        Guid applicationId,
        Guid reviewerUserId,
        UserRole reviewerRole,
        UpdateApplicationStatusRequest request,
        CancellationToken cancellationToken = default);

    Task<KycDocumentDto> ReviewKycDocumentAsync(
        Guid documentId,
        Guid reviewerUserId,
        ReviewKycDocumentRequest request,
        CancellationToken cancellationToken = default);
}
