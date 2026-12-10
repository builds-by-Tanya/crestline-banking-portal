using System.Security.Claims;
using Crestline.Core.DTOs.Support;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crestline.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tickets")]
public sealed class SupportTicketsController(ISupportTicketService ticketService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<SupportTicketDetailDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SupportTicketDetailDto>> CreateTicket(
        [FromBody] CreateTicketRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var created = await ticketService.CreateTicketAsync(userId, request, cancellationToken);
        return CreatedAtAction(nameof(GetTicketById), new { id = created.Id }, created);
    }

    [HttpGet("mine")]
    [ProducesResponseType<IReadOnlyList<SupportTicketListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SupportTicketListItemDto>>> GetMyTickets(
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var tickets = await ticketService.GetCustomerTicketsAsync(userId, cancellationToken);
        return Ok(tickets);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType<SupportTicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupportTicketDetailDto>> GetTicketById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var role = GetAuthenticatedUserRole();
        var detail = await ticketService.GetTicketDetailAsync(id, userId, role, cancellationToken);
        return Ok(detail);
    }

    [HttpPost("{id:guid}/messages")]
    [ProducesResponseType<TicketMessageDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketMessageDto>> AddMessage(
        Guid id,
        [FromBody] AddTicketMessageRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var role = GetAuthenticatedUserRole();
        var message = await ticketService.AddMessageAsync(id, userId, role, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, message);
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
