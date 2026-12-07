using Crestline.Core.Enums;

namespace Crestline.Core.Interfaces;

public sealed record DecisionEmailPayload(
    string RecipientEmail,
    string RecipientName,
    string ReferenceNumber,
    string ProductName,
    ApplicationStatus Decision,
    string? DecisionNotes
);

public interface IExternalNotificationSender
{
    Task<EmailDeliveryStatus> SendApplicationDecisionAsync(
        DecisionEmailPayload payload,
        CancellationToken cancellationToken = default);
}
