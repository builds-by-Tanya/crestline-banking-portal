using System.Net;
using System.Text.Json;
using Amazon.SimpleEmail;
using Amazon.SimpleEmail.Model;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Crestline.Core.Enums;
using Crestline.Core.Formatting;
using Crestline.Core.Interfaces;
using Crestline.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crestline.Infrastructure.Services;

public sealed class AwsNotificationSender(
    IAmazonSimpleEmailService sesClient,
    IAmazonSimpleNotificationService snsClient,
    IOptions<AwsOptions> awsOptions,
    ILogger<AwsNotificationSender> logger) : IExternalNotificationSender
{
    private readonly AwsOptions _options = awsOptions.Value;

    public async Task<EmailDeliveryStatus> SendApplicationDecisionAsync(
        DecisionEmailPayload payload,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.SesSenderEmail))
        {
            logger.LogWarning("AWS:SesSenderEmail is not configured; skipping SES email for {ReferenceNumber}.", payload.ReferenceNumber);
            return EmailDeliveryStatus.Failed;
        }

        var (subject, textBody, htmlBody) = BuildEmailContent(payload);
        var emailStatus = EmailDeliveryStatus.Sent;

        try
        {
            var emailRequest = new SendEmailRequest
            {
                Source = _options.SesSenderEmail,
                Destination = new Destination
                {
                    ToAddresses = [payload.RecipientEmail]
                },
                Message = new Message
                {
                    Subject = new Content(subject),
                    Body = new Body
                    {
                        Text = new Content(textBody),
                        Html = new Content(htmlBody)
                    }
                }
            };

            await sesClient.SendEmailAsync(emailRequest, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to send SES decision email for {ReferenceNumber}.", payload.ReferenceNumber);
            emailStatus = EmailDeliveryStatus.Failed;
        }

        if (!string.IsNullOrWhiteSpace(_options.SnsTopicArn))
        {
            try
            {
                var eventType = payload.Decision == ApplicationStatus.Approved
                    ? "ApplicationApproved"
                    : "ApplicationRejected";

                var eventBody = JsonSerializer.Serialize(new
                {
                    eventType,
                    referenceNumber = payload.ReferenceNumber,
                    productName = payload.ProductName,
                    requestedAmount = payload.RequestedAmount,
                    currency = "INR",
                    decision = payload.Decision.ToString(),
                    decisionNotes = payload.DecisionNotes,
                    recipientEmail = payload.RecipientEmail,
                    occurredAt = DateTime.UtcNow
                });

                var publishRequest = new PublishRequest
                {
                    TopicArn = _options.SnsTopicArn,
                    Subject = subject,
                    Message = eventBody,
                    MessageAttributes = new Dictionary<string, MessageAttributeValue>
                    {
                        ["eventType"] = new()
                        {
                            DataType = "String",
                            StringValue = eventType
                        }
                    }
                };

                await snsClient.PublishAsync(publishRequest, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to publish SNS decision event for {ReferenceNumber}.", payload.ReferenceNumber);
            }
        }

        return emailStatus;
    }

    internal static (string Subject, string TextBody, string HtmlBody) BuildEmailContent(
        DecisionEmailPayload payload)
    {
        var decisionLabel = payload.Decision == ApplicationStatus.Approved ? "Approved" : "Declined";
        var subject = $"Crestline Banking: Application {payload.ReferenceNumber} {decisionLabel}";
        var notesSection = string.IsNullOrWhiteSpace(payload.DecisionNotes)
            ? "No additional reviewer notes were provided."
            : payload.DecisionNotes.Trim();
        var formattedAmount = payload.RequestedAmount.HasValue
            ? InrFormatter.Format(payload.RequestedAmount.Value, includeDecimals: true)
            : null;
        var amountLine = formattedAmount is not null
            ? $"Requested Amount: {formattedAmount} (INR)\n"
            : string.Empty;

        var textBody =
            $"Hello {payload.RecipientName},\n\n" +
            $"Your application {payload.ReferenceNumber} for {payload.ProductName} has been {decisionLabel.ToLowerInvariant()}.\n\n" +
            amountLine +
            $"Decision: {decisionLabel}\n" +
            $"Reviewer Notes: {notesSection}\n\n" +
            "You can view the full timeline in the Crestline Banking Customer Portal.\n\n" +
            "Crestline Banking Operations";

        var encodedName = WebUtility.HtmlEncode(payload.RecipientName);
        var encodedRef = WebUtility.HtmlEncode(payload.ReferenceNumber);
        var encodedProduct = WebUtility.HtmlEncode(payload.ProductName);
        var encodedNotes = WebUtility.HtmlEncode(notesSection);
        var amountRow = formattedAmount is not null
            ? $"<tr><td style=\"padding:8px 12px;border-bottom:1px solid #E2E8F0;color:#475569;\">Requested Amount</td><td style=\"padding:8px 12px;border-bottom:1px solid #E2E8F0;\">{WebUtility.HtmlEncode(formattedAmount)} (INR)</td></tr>"
            : string.Empty;

        var htmlBody =
            $"<div style=\"font-family:Arial,sans-serif;color:#0F172A;line-height:1.5;max-width:560px;\">" +
            $"<p>Hello {encodedName},</p>" +
            $"<p>Your application <strong>{encodedRef}</strong> for <strong>{encodedProduct}</strong> has been <strong>{decisionLabel.ToLowerInvariant()}</strong>.</p>" +
            $"<table style=\"border-collapse:collapse;margin:16px 0;width:100%;border:1px solid #E2E8F0;\">" +
            $"<tr><td style=\"padding:8px 12px;border-bottom:1px solid #E2E8F0;color:#475569;width:140px;\">Reference</td><td style=\"padding:8px 12px;border-bottom:1px solid #E2E8F0;font-family:monospace;\">{encodedRef}</td></tr>" +
            $"<tr><td style=\"padding:8px 12px;border-bottom:1px solid #E2E8F0;color:#475569;\">Product</td><td style=\"padding:8px 12px;border-bottom:1px solid #E2E8F0;\">{encodedProduct}</td></tr>" +
            amountRow +
            $"<tr><td style=\"padding:8px 12px;border-bottom:1px solid #E2E8F0;color:#475569;\">Decision</td><td style=\"padding:8px 12px;border-bottom:1px solid #E2E8F0;\">{decisionLabel}</td></tr>" +
            $"<tr><td style=\"padding:8px 12px;color:#475569;\">Notes</td><td style=\"padding:8px 12px;\">{encodedNotes}</td></tr>" +
            $"</table>" +
            $"<p style=\"color:#475569;font-size:13px;\">Crestline Banking Operations</p>" +
            $"</div>";

        return (subject, textBody, htmlBody);
    }
}
