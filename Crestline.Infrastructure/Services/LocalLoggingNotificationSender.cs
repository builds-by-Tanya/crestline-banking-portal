using Crestline.Core.Enums;
using Crestline.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace Crestline.Infrastructure.Services;

public sealed class LocalLoggingNotificationSender(
    ILogger<LocalLoggingNotificationSender> logger) : IExternalNotificationSender
{
    public Task<EmailDeliveryStatus> SendApplicationDecisionAsync(
        DecisionEmailPayload payload,
        CancellationToken cancellationToken = default)
    {
        var (subject, textBody, _) = AwsNotificationSender.BuildEmailContent(payload);

        logger.LogInformation(
            "Simulated local decision notification -> To: {Recipient} | Subject: {Subject} | Body:\n{Body}",
            payload.RecipientEmail,
            subject,
            textBody);

        return Task.FromResult(EmailDeliveryStatus.SimulatedLocal);
    }
}
