using System.Security.Claims;
using Crestline.Core.DTOs.Applications;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crestline.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/applications")]
public sealed class ApplicationsController(IApplicationService applicationService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<ProductApplicationDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductApplicationDto>> CreateApplication(
        [FromBody] CreateApplicationRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var created = await applicationService.CreateApplicationAsync(userId, request, cancellationToken);
        return CreatedAtAction(nameof(GetApplicationById), new { id = created.Id }, created);
    }

    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<ProductApplicationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProductApplicationDto>>> GetMyApplications(
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var applications = await applicationService.GetUserApplicationsAsync(userId, cancellationToken);
        return Ok(applications);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProductApplicationDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductApplicationDetailDto>> GetApplicationById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var role = GetAuthenticatedUserRole();
        var application = await applicationService.GetApplicationByIdAsync(id, userId, role, cancellationToken);
        return Ok(application);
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
        return Enum.TryParse<UserRole>(raw, out var role) ? role : UserRole.Customer;
    }
}
