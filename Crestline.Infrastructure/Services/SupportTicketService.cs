using System.Security.Cryptography;
using System.Text.Json;
using Crestline.Core.DTOs.Support;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crestline.Infrastructure.Services;

public sealed class SupportTicketService(AppDbContext dbContext) : ISupportTicketService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<SupportTicketDetailDto> CreateTicketAsync(
        Guid customerUserId,
        CreateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string[]>();
        var subject = (request.Subject ?? string.Empty).Trim();
        var body = (request.Message ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(subject))
            errors["Subject"] = ["Subject is required."];
        else if (subject.Length > 200)
            errors["Subject"] = ["Subject cannot exceed 200 characters."];

        if (!Enum.TryParse<TicketCategory>(request.Category?.Trim(), ignoreCase: true, out var category) ||
            !Enum.IsDefined(category))
        {
            errors["Category"] = ["Select a valid ticket category."];
        }

        if (string.IsNullOrWhiteSpace(body))
            errors["Message"] = ["Initial message is required."];
        else if (body.Length > 4000)
            errors["Message"] = ["Message cannot exceed 4000 characters."];

        if (errors.Count > 0)
            throw new DomainValidationException("Ticket validation failed.", errors);

        if (request.ProductApplicationId.HasValue)
        {
            var app = await dbContext.ProductApplications
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.Id == request.ProductApplicationId.Value, cancellationToken);

            if (app is null)
                throw new NotFoundException("Linked product application was not found.");

            if (app.UserId != customerUserId)
                throw new ForbiddenException("Cannot link another customer's application to your ticket.");
        }

        var now = DateTime.UtcNow;
        var ticketNumber = await GenerateUniqueTicketNumberAsync(cancellationToken);

        var ticket = new SupportTicket
        {
            Id = Guid.NewGuid(),
            TicketNumber = ticketNumber,
            CustomerUserId = customerUserId,
            ProductApplicationId = request.ProductApplicationId,
            Subject = subject,
            Category = category,
            Priority = TicketPriority.Normal,
            Status = TicketStatus.Open,
            CreatedAt = now,
            UpdatedAt = now,
            Messages =
            [
                new TicketMessage
                {
                    Id = Guid.NewGuid(),
                    SenderUserId = customerUserId,
                    SenderRole = UserRole.Customer.ToString(),
                    Body = body,
                    IsInternalNote = false,
                    CreatedAt = now
                }
            ]
        };

        dbContext.SupportTickets.Add(ticket);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetTicketDetailAsync(ticket.Id, customerUserId, UserRole.Customer, cancellationToken);
    }

    public async Task<IReadOnlyList<SupportTicketListItemDto>> GetCustomerTicketsAsync(
        Guid customerUserId,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.SupportTickets
            .AsNoTracking()
            .Where(t => t.CustomerUserId == customerUserId)
            .OrderByDescending(t => t.UpdatedAt)
            .Select(t => new SupportTicketListItemDto(
                t.Id,
                t.TicketNumber,
                t.Subject,
                t.Category.ToString(),
                t.Priority.ToString(),
                t.Status.ToString(),
                t.CustomerUser.Profile != null
                    ? (t.CustomerUser.Profile.FirstName + " " + t.CustomerUser.Profile.LastName).Trim()
                    : t.CustomerUser.Email,
                t.CustomerUser.Email,
                t.ProductApplicationId,
                t.ProductApplication != null ? t.ProductApplication.ReferenceNumber : null,
                null,
                t.Messages.Count(m => !m.IsInternalNote),
                t.CreatedAt,
                t.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SupportTicketListItemDto>> GetSupportDeskTicketsAsync(
        TicketStatus? status = null,
        TicketPriority? priority = null,
        SentimentLabel? sentiment = null,
        string? search = null,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.SupportTickets
            .AsNoTracking()
            .AsQueryable();

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        if (priority.HasValue)
            query = query.Where(t => t.Priority == priority.Value);

        if (sentiment.HasValue)
            query = query.Where(t => t.AiAnalysis != null && t.AiAnalysis.Sentiment == sentiment.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(t =>
                EF.Functions.ILike(t.TicketNumber, term) ||
                EF.Functions.ILike(t.Subject, term) ||
                EF.Functions.ILike(t.CustomerUser.Email, term));
        }

        return await query
            .OrderByDescending(t => t.UpdatedAt)
            .Select(t => new SupportTicketListItemDto(
                t.Id,
                t.TicketNumber,
                t.Subject,
                t.Category.ToString(),
                t.Priority.ToString(),
                t.Status.ToString(),
                t.CustomerUser.Profile != null
                    ? (t.CustomerUser.Profile.FirstName + " " + t.CustomerUser.Profile.LastName).Trim()
                    : t.CustomerUser.Email,
                t.CustomerUser.Email,
                t.ProductApplicationId,
                t.ProductApplication != null ? t.ProductApplication.ReferenceNumber : null,
                t.AiAnalysis != null ? t.AiAnalysis.Sentiment.ToString() : null,
                t.Messages.Count,
                t.CreatedAt,
                t.UpdatedAt))
            .ToListAsync(cancellationToken);
    }

    public async Task<SupportTicketDetailDto> GetTicketDetailAsync(
        Guid ticketId,
        Guid requesterUserId,
        UserRole requesterRole,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.SupportTickets
            .AsNoTracking()
            .Include(t => t.CustomerUser)
                .ThenInclude(u => u.Profile)
            .Include(t => t.ProductApplication)
                .ThenInclude(a => a!.BankingProduct)
            .Include(t => t.Messages)
                .ThenInclude(m => m.SenderUser)
                    .ThenInclude(u => u.Profile)
            .Include(t => t.AiAnalysis)
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
            throw new NotFoundException("Support ticket was not found.");

        var isStaff = requesterRole is UserRole.SupportAgent or UserRole.Admin;
        if (!isStaff && ticket.CustomerUserId != requesterUserId)
            throw new ForbiddenException("You do not have access to this support ticket.");

        var visibleMessages = ticket.Messages
            .Where(m => isStaff || !m.IsInternalNote)
            .OrderBy(m => m.CreatedAt)
            .Select(m =>
            {
                var senderName = m.SenderUser.Profile is not null
                    ? $"{m.SenderUser.Profile.FirstName} {m.SenderUser.Profile.LastName}".Trim()
                    : m.SenderUser.Email;

                return new TicketMessageDto(
                    m.Id,
                    m.SenderUserId,
                    string.IsNullOrWhiteSpace(senderName) ? m.SenderUser.Email : senderName,
                    m.SenderRole,
                    m.Body,
                    m.IsInternalNote,
                    m.CreatedAt);
            })
            .ToList();

        var customerName = ticket.CustomerUser.Profile is not null
            ? $"{ticket.CustomerUser.Profile.FirstName} {ticket.CustomerUser.Profile.LastName}".Trim()
            : ticket.CustomerUser.Email;

        return new SupportTicketDetailDto(
            ticket.Id,
            ticket.TicketNumber,
            ticket.CustomerUserId,
            string.IsNullOrWhiteSpace(customerName) ? ticket.CustomerUser.Email : customerName,
            ticket.CustomerUser.Email,
            ticket.CustomerUser.Profile?.PhoneNumber ?? string.Empty,
            ticket.CustomerUser.Profile?.KycStatus.ToString() ?? KycStatus.NotSubmitted.ToString(),
            ticket.AssignedAgentUserId,
            ticket.ProductApplicationId,
            ticket.ProductApplication?.ReferenceNumber,
            ticket.ProductApplication?.BankingProduct?.Name,
            ticket.ProductApplication?.Status.ToString(),
            ticket.ProductApplication?.RequestedAmount,
            ticket.Subject,
            ticket.Category.ToString(),
            ticket.Priority.ToString(),
            ticket.Status.ToString(),
            ticket.CreatedAt,
            ticket.UpdatedAt,
            visibleMessages,
            isStaff && ticket.AiAnalysis is not null ? MapAnalysisDto(ticket.AiAnalysis) : null);
    }

    public async Task<TicketMessageDto> AddMessageAsync(
        Guid ticketId,
        Guid senderUserId,
        UserRole senderRole,
        AddTicketMessageRequest request,
        CancellationToken cancellationToken = default)
    {
        var body = (request.Body ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(body) || body.Length > 4000)
        {
            throw new DomainValidationException(
                "Message body must be between 1 and 4000 characters.",
                new Dictionary<string, string[]>
                {
                    ["Body"] = ["Message body is required and cannot exceed 4000 characters."]
                });
        }

        var ticket = await dbContext.SupportTickets
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
            throw new NotFoundException("Support ticket was not found.");

        var isStaff = senderRole is UserRole.SupportAgent or UserRole.Admin;
        if (!isStaff && ticket.CustomerUserId != senderUserId)
            throw new ForbiddenException("You do not have access to reply to this ticket.");

        var isInternalNote = isStaff && request.IsInternalNote;
        var now = DateTime.UtcNow;

        if (!isStaff)
        {
            if (ticket.Status == TicketStatus.WaitingOnCustomer)
                ticket.Status = TicketStatus.InProgress;
        }
        else
        {
            if (ticket.AssignedAgentUserId is null)
                ticket.AssignedAgentUserId = senderUserId;

            if (!string.IsNullOrWhiteSpace(request.Status))
            {
                if (!Enum.TryParse<TicketStatus>(request.Status.Trim(), ignoreCase: true, out var newStatus) ||
                    !Enum.IsDefined(newStatus))
                {
                    throw new DomainValidationException(
                        "Invalid ticket status.",
                        new Dictionary<string, string[]>
                        {
                            ["Status"] = ["Allowed values: Open, InProgress, WaitingOnCustomer, Resolved, Closed."]
                        });
                }
                ticket.Status = newStatus;
            }
            else if (!isInternalNote && ticket.Status == TicketStatus.Open)
            {
                ticket.Status = TicketStatus.WaitingOnCustomer;
            }
        }

        ticket.UpdatedAt = now;

        var message = new TicketMessage
        {
            Id = Guid.NewGuid(),
            SupportTicketId = ticket.Id,
            SenderUserId = senderUserId,
            SenderRole = senderRole.ToString(),
            Body = body,
            IsInternalNote = isInternalNote,
            CreatedAt = now
        };

        dbContext.TicketMessages.Add(message);
        await dbContext.SaveChangesAsync(cancellationToken);

        var sender = await dbContext.Users
            .AsNoTracking()
            .Include(u => u.Profile)
            .FirstAsync(u => u.Id == senderUserId, cancellationToken);

        var senderName = sender.Profile is not null
            ? $"{sender.Profile.FirstName} {sender.Profile.LastName}".Trim()
            : sender.Email;

        return new TicketMessageDto(
            message.Id,
            message.SenderUserId,
            string.IsNullOrWhiteSpace(senderName) ? sender.Email : senderName,
            message.SenderRole,
            message.Body,
            message.IsInternalNote,
            message.CreatedAt);
    }

    public async Task<SupportTicketDetailDto> UpdateTicketAsync(
        Guid ticketId,
        UpdateTicketRequest request,
        CancellationToken cancellationToken = default)
    {
        var ticket = await dbContext.SupportTickets
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
            throw new NotFoundException("Support ticket was not found.");

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            if (!Enum.TryParse<TicketStatus>(request.Status.Trim(), ignoreCase: true, out var parsedStatus) ||
                !Enum.IsDefined(parsedStatus))
            {
                throw new DomainValidationException(
                    "Invalid ticket status.",
                    new Dictionary<string, string[]>
                    {
                        ["Status"] = ["Allowed values: Open, InProgress, WaitingOnCustomer, Resolved, Closed."]
                    });
            }
            ticket.Status = parsedStatus;
        }

        if (!string.IsNullOrWhiteSpace(request.Priority))
        {
            if (!Enum.TryParse<TicketPriority>(request.Priority.Trim(), ignoreCase: true, out var parsedPriority) ||
                !Enum.IsDefined(parsedPriority))
            {
                throw new DomainValidationException(
                    "Invalid ticket priority.",
                    new Dictionary<string, string[]>
                    {
                        ["Priority"] = ["Allowed values: Low, Normal, High, Urgent."]
                    });
            }
            ticket.Priority = parsedPriority;
        }

        if (request.AssignedAgentUserId.HasValue)
        {
            var agentExists = await dbContext.Users
                .AsNoTracking()
                .AnyAsync(
                    u => u.Id == request.AssignedAgentUserId.Value &&
                         (u.Role == UserRole.SupportAgent || u.Role == UserRole.Admin),
                    cancellationToken);

            if (!agentExists)
                throw new NotFoundException("Assigned support agent was not found.");

            ticket.AssignedAgentUserId = request.AssignedAgentUserId;
        }

        ticket.UpdatedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await GetTicketDetailAsync(ticket.Id, Guid.Empty, UserRole.Admin, cancellationToken);
    }

    internal static TicketAiAnalysisDto MapAnalysisDto(TicketAiAnalysis entity)
    {
        List<NextBestActionDto> actions;
        try
        {
            actions = JsonSerializer.Deserialize<List<NextBestActionDto>>(entity.NextBestActionsJson, JsonOptions)
                ?? [];
        }
        catch
        {
            actions = [];
        }

        return new TicketAiAnalysisDto(
            entity.Id,
            entity.Summary,
            entity.Sentiment.ToString(),
            entity.SentimentPositiveScore,
            entity.SentimentNegativeScore,
            entity.SentimentNeutralScore,
            entity.SentimentMixedScore,
            entity.SuggestedResponse,
            entity.ResponseTone,
            actions,
            entity.ModelProvider,
            entity.AnalyzedAt);
    }

    private async Task<string> GenerateUniqueTicketNumberAsync(CancellationToken cancellationToken)
    {
        const string chars = "0123456789";
        var year = DateTime.UtcNow.Year;

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var suffix = RandomNumberGenerator.GetString(chars, 5);
            var candidate = $"SUP-{year}-{suffix}";
            var exists = await dbContext.SupportTickets
                .AsNoTracking()
                .AnyAsync(t => t.TicketNumber == candidate, cancellationToken);

            if (!exists)
                return candidate;
        }

        return $"SUP-{year}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
    }
}
