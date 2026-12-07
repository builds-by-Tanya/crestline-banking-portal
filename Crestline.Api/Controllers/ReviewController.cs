using System.Security.Claims;
using Crestline.Core.DTOs.Kyc;
using Crestline.Core.DTOs.Review;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crestline.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin,SupportAgent")]
[Route("api/review")]
public sealed class ReviewController(IApplicationReviewService reviewService) : ControllerBase
{
    [HttpGet("applications")]
    [ProducesResponseType<IReadOnlyList<ReviewApplicationListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ReviewApplicationListItemDto>>> GetApplications(
        [FromQuery] string? status,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        ApplicationStatus? parsedStatus = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<ApplicationStatus>(status.Trim(), ignoreCase: true, out var value) ||
                !Enum.IsDefined(value))
            {
                throw new DomainValidationException(
                    "Invalid status filter.",
                    new Dictionary<string, string[]>
                    {
                        ["status"] = ["Allowed values: Submitted, UnderReview, Approved, Rejected."]
                    });
            }
            parsedStatus = value;
        }

        var items = await reviewService.GetApplicationsAsync(parsedStatus, search, cancellationToken);
        return Ok(items);
    }

    [HttpGet("applications/{id:guid}")]
    [ProducesResponseType<ReviewApplicationDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewApplicationDetailDto>> GetApplicationDetail(
        Guid id,
        CancellationToken cancellationToken)
    {
        var detail = await reviewService.GetApplicationDetailAsync(id, cancellationToken);
        return Ok(detail);
    }

    [HttpPatch("applications/{id:guid}/status")]
    [ProducesResponseType<ReviewDecisionResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReviewDecisionResultDto>> UpdateApplicationStatus(
        Guid id,
        [FromBody] UpdateApplicationStatusRequest request,
        CancellationToken cancellationToken)
    {
        var reviewerId = GetAuthenticatedUserId();
        var reviewerRole = GetAuthenticatedUserRole();
        var result = await reviewService.UpdateApplicationStatusAsync(
            id,
            reviewerId,
            reviewerRole,
            request,
            cancellationToken);
        return Ok(result);
    }

    [HttpPatch("kyc/{documentId:guid}")]
    [ProducesResponseType<KycDocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<KycDocumentDto>> ReviewKycDocument(
        Guid documentId,
        [FromBody] ReviewKycDocumentRequest request,
        CancellationToken cancellationToken)
    {
        var reviewerId = GetAuthenticatedUserId();
        var updated = await reviewService.ReviewKycDocumentAsync(
            documentId,
            reviewerId,
            request,
            cancellationToken);
        return Ok(updated);
    }

    private Guid GetAuthenticatedUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!Guid.TryParse(raw, out var userId))
            throw new UnauthorizedException("Invalid authentication token.");
        return userId;
    }

    private UserRole GetAuthenticatedUserRole()
    {
        var raw = User.FindFirstValue(ClaimTypes.Role);
        return Enum.TryParse<UserRole>(raw, out var role) ? role : UserRole.SupportAgent;
    }
}
