using Crestline.Core.DTOs.Support;
using Crestline.Core.Enums;

namespace Crestline.Core.Interfaces;

public interface ISupportTicketService
{
    Task<SupportTicketDetailDto> CreateTicketAsync(
        Guid customerUserId,
        CreateTicketRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SupportTicketListItemDto>> GetCustomerTicketsAsync(
        Guid customerUserId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SupportTicketListItemDto>> GetSupportDeskTicketsAsync(
        TicketStatus? status = null,
        TicketPriority? priority = null,
        SentimentLabel? sentiment = null,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<SupportTicketDetailDto> GetTicketDetailAsync(
        Guid ticketId,
        Guid requesterUserId,
        UserRole requesterRole,
        CancellationToken cancellationToken = default);

    Task<TicketMessageDto> AddMessageAsync(
        Guid ticketId,
        Guid senderUserId,
        UserRole senderRole,
        AddTicketMessageRequest request,
        CancellationToken cancellationToken = default);

    Task<SupportTicketDetailDto> UpdateTicketAsync(
        Guid ticketId,
        UpdateTicketRequest request,
        CancellationToken cancellationToken = default);
}
