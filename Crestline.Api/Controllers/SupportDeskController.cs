using System.Security.Claims;
using Crestline.Core.DTOs.Support;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Crestline.Api.Controllers;

[ApiController]
[Authorize(Roles = "SupportAgent,Admin")]
[Route("api/support-desk")]
public sealed class SupportDeskController(
    ISupportTicketService ticketService,
    ISupportAiAssistantService aiAssistantService) : ControllerBase
{
    [HttpGet("tickets")]
    [ProducesResponseType<IReadOnlyList<SupportTicketListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<SupportTicketListItemDto>>> GetTickets(
        [FromQuery] string? status,
        [FromQuery] string? priority,
        [FromQuery] string? sentiment,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var parsedStatus = ParseOptionalEnum<TicketStatus>(status, "status");
        var parsedPriority = ParseOptionalEnum<TicketPriority>(priority, "priority");
        var parsedSentiment = ParseOptionalEnum<SentimentLabel>(sentiment, "sentiment");

        var tickets = await ticketService.GetSupportDeskTicketsAsync(
            parsedStatus,
            parsedPriority,
            parsedSentiment,
            search,
            cancellationToken);

        return Ok(tickets);
    }

    [HttpGet("tickets/{id:guid}")]
    [ProducesResponseType<SupportTicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupportTicketDetailDto>> GetTicketDetail(
        Guid id,
        CancellationToken cancellationToken)
    {
        var userId = GetAuthenticatedUserId();
        var role = GetAuthenticatedUserRole();
        var detail = await ticketService.GetTicketDetailAsync(id, userId, role, cancellationToken);
        return Ok(detail);
    }

    [HttpPatch("tickets/{id:guid}")]
    [ProducesResponseType<SupportTicketDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupportTicketDetailDto>> UpdateTicket(
        Guid id,
        [FromBody] UpdateTicketRequest request,
        CancellationToken cancellationToken)
    {
        var updated = await ticketService.UpdateTicketAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("tickets/{id:guid}/analyze")]
    [ProducesResponseType<TicketAiAnalysisDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketAiAnalysisDto>> AnalyzeTicket(
        Guid id,
        [FromBody] AnalyzeTicketRequest? request,
        CancellationToken cancellationToken)
    {
        var tone = ParseTone(request?.Tone);
        var analysis = await aiAssistantService.AnalyzeTicketAsync(id, tone, cancellationToken);
        return Ok(analysis);
    }

    [HttpPost("tickets/{id:guid}/suggest-reply")]
    [ProducesResponseType<TicketAiAnalysisDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketAiAnalysisDto>> SuggestReply(
        Guid id,
        [FromBody] AnalyzeTicketRequest? request,
        CancellationToken cancellationToken)
    {
        var tone = ParseTone(request?.Tone);
        var analysis = await aiAssistantService.RegenerateSuggestedReplyAsync(id, tone, cancellationToken);
        return Ok(analysis);
    }

    private static ResponseTone ParseTone(string? rawTone)
    {
        if (string.IsNullOrWhiteSpace(rawTone))
            return ResponseTone.Standard;

        if (!Enum.TryParse<ResponseTone>(rawTone.Trim(), ignoreCase: true, out var tone) ||
            !Enum.IsDefined(tone))
        {
            throw new DomainValidationException(
                "Invalid response tone.",
                new Dictionary<string, string[]>
                {
                    ["Tone"] = ["Allowed values: Standard, Concise, DeEscalation."]
                });
        }

        return tone;
    }

    private static TEnum? ParseOptionalEnum<TEnum>(string? raw, string paramName)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        if (!Enum.TryParse<TEnum>(raw.Trim(), ignoreCase: true, out var parsed) ||
            !Enum.IsDefined(parsed))
        {
            throw new DomainValidationException(
                $"Invalid {paramName} filter.",
                new Dictionary<string, string[]>
                {
                    [paramName] = [$"Invalid {paramName} value '{raw}'."]
                });
        }

        return parsed;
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
