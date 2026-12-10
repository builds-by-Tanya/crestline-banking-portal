using Crestline.Core.DTOs.Support;
using Crestline.Core.Enums;

namespace Crestline.Core.Interfaces;

public interface ISupportAiAssistantService
{
    Task<TicketAiAnalysisDto> AnalyzeTicketAsync(
        Guid ticketId,
        ResponseTone tone = ResponseTone.Standard,
        CancellationToken cancellationToken = default);

    Task<TicketAiAnalysisDto> RegenerateSuggestedReplyAsync(
        Guid ticketId,
        ResponseTone tone,
        CancellationToken cancellationToken = default);
}
