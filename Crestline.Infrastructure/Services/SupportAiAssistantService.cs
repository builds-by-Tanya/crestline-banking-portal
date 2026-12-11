using System.Text.Json;
using Amazon.Runtime;
using Crestline.Core.DTOs.Support;
using Crestline.Core.Entities;
using Crestline.Core.Enums;
using Crestline.Core.Exceptions;
using Crestline.Core.Interfaces;
using Crestline.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Crestline.Infrastructure.Services;

public sealed class SupportAiAssistantService(
    AppDbContext dbContext,
    ISentimentAnalyzer sentimentAnalyzer,
    ITicketReasoningClient reasoningClient,
    LocalSupportAiFallbackService? devFallback = null,
    bool allowDevCredentialFallback = false,
    ILogger<SupportAiAssistantService>? logger = null) : ISupportAiAssistantService
{
    public async Task<TicketAiAnalysisDto> AnalyzeTicketAsync(
        Guid ticketId,
        ResponseTone tone = ResponseTone.Standard,
        CancellationToken cancellationToken = default)
    {
        var ticket = await LoadTicketWithContextAsync(ticketId, cancellationToken);
        var customerText = BuildCustomerMessagesText(ticket);
        var sentiment = await AnalyzeSentimentWithDevFallbackAsync(customerText, cancellationToken);

        var reasoningInput = BuildReasoningInput(ticket, sentiment.Label, tone);
        var reasoning = await GenerateReasoningWithDevFallbackAsync(reasoningInput, cancellationToken);

        var now = DateTime.UtcNow;
        var actionsJson = JsonSerializer.Serialize(reasoning.NextBestActions);

        if (ticket.AiAnalysis is null)
        {
            ticket.AiAnalysis = new TicketAiAnalysis
            {
                Id = Guid.NewGuid(),
                SupportTicketId = ticket.Id,
                Summary = reasoning.Summary,
                Sentiment = sentiment.Label,
                SentimentPositiveScore = sentiment.PositiveScore,
                SentimentNegativeScore = sentiment.NegativeScore,
                SentimentNeutralScore = sentiment.NeutralScore,
                SentimentMixedScore = sentiment.MixedScore,
                SuggestedResponse = reasoning.SuggestedResponse,
                ResponseTone = tone.ToString(),
                NextBestActionsJson = actionsJson,
                ModelProvider = reasoning.ModelProvider,
                AnalyzedAt = now
            };
            dbContext.TicketAiAnalyses.Add(ticket.AiAnalysis);
        }
        else
        {
            ticket.AiAnalysis.Summary = reasoning.Summary;
            ticket.AiAnalysis.Sentiment = sentiment.Label;
            ticket.AiAnalysis.SentimentPositiveScore = sentiment.PositiveScore;
            ticket.AiAnalysis.SentimentNegativeScore = sentiment.NegativeScore;
            ticket.AiAnalysis.SentimentNeutralScore = sentiment.NeutralScore;
            ticket.AiAnalysis.SentimentMixedScore = sentiment.MixedScore;
            ticket.AiAnalysis.SuggestedResponse = reasoning.SuggestedResponse;
            ticket.AiAnalysis.ResponseTone = tone.ToString();
            ticket.AiAnalysis.NextBestActionsJson = actionsJson;
            ticket.AiAnalysis.ModelProvider = reasoning.ModelProvider;
            ticket.AiAnalysis.AnalyzedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return SupportTicketService.MapAnalysisDto(ticket.AiAnalysis);
    }

    public async Task<TicketAiAnalysisDto> RegenerateSuggestedReplyAsync(
        Guid ticketId,
        ResponseTone tone,
        CancellationToken cancellationToken = default)
    {
        var ticket = await LoadTicketWithContextAsync(ticketId, cancellationToken);
        if (ticket.AiAnalysis is null)
        {
            return await AnalyzeTicketAsync(ticketId, tone, cancellationToken);
        }

        var reasoningInput = BuildReasoningInput(ticket, ticket.AiAnalysis.Sentiment, tone);
        var reasoning = await GenerateReasoningWithDevFallbackAsync(reasoningInput, cancellationToken);

        ticket.AiAnalysis.SuggestedResponse = reasoning.SuggestedResponse;
        ticket.AiAnalysis.ResponseTone = tone.ToString();
        ticket.AiAnalysis.ModelProvider = reasoning.ModelProvider;
        ticket.AiAnalysis.AnalyzedAt = DateTime.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        return SupportTicketService.MapAnalysisDto(ticket.AiAnalysis);
    }

    private async Task<SupportTicket> LoadTicketWithContextAsync(
        Guid ticketId,
        CancellationToken cancellationToken)
    {
        var ticket = await dbContext.SupportTickets
            .Include(t => t.CustomerUser)
                .ThenInclude(u => u.Profile)
            .Include(t => t.ProductApplication)
                .ThenInclude(a => a!.BankingProduct)
            .Include(t => t.Messages)
            .Include(t => t.AiAnalysis)
            .FirstOrDefaultAsync(t => t.Id == ticketId, cancellationToken);

        if (ticket is null)
            throw new NotFoundException("Support ticket was not found.");

        return ticket;
    }

    private static string BuildCustomerMessagesText(SupportTicket ticket)
    {
        var customerTexts = ticket.Messages
            .Where(m => !m.IsInternalNote && string.Equals(m.SenderRole, "Customer", StringComparison.OrdinalIgnoreCase))
            .OrderBy(m => m.CreatedAt)
            .Select(m => m.Body)
            .ToList();

        return customerTexts.Count > 0 ? string.Join("\n\n", customerTexts) : ticket.Subject;
    }

    private static TicketReasoningInput BuildReasoningInput(
        SupportTicket ticket,
        SentimentLabel sentiment,
        ResponseTone tone)
    {
        var customerName = ticket.CustomerUser.Profile is not null
            ? $"{ticket.CustomerUser.Profile.FirstName} {ticket.CustomerUser.Profile.LastName}".Trim()
            : ticket.CustomerUser.Email;

        var kycStatus = ticket.CustomerUser.Profile?.KycStatus.ToString() ?? KycStatus.NotSubmitted.ToString();

        var messages = ticket.Messages
            .Where(m => !m.IsInternalNote)
            .OrderBy(m => m.CreatedAt)
            .Select(m => new TicketMessageContext(m.SenderRole, m.Body, m.CreatedAt))
            .ToList();

        return new TicketReasoningInput(
            ticket.TicketNumber,
            ticket.Subject,
            ticket.Category.ToString(),
            string.IsNullOrWhiteSpace(customerName) ? ticket.CustomerUser.Email : customerName,
            kycStatus,
            ticket.ProductApplication?.ReferenceNumber,
            ticket.ProductApplication?.BankingProduct?.Name,
            ticket.ProductApplication?.Status.ToString(),
            sentiment,
            tone,
            messages,
            ticket.ProductApplication?.RequestedAmount);
    }

    private async Task<SentimentResult> AnalyzeSentimentWithDevFallbackAsync(
        string customerText,
        CancellationToken cancellationToken)
    {
        try
        {
            return await sentimentAnalyzer.AnalyzeAsync(customerText, cancellationToken);
        }
        catch (AmazonClientException ex) when (allowDevCredentialFallback && devFallback is not null)
        {
            logger?.LogWarning(
                ex,
                "Amazon Comprehend credentials unavailable in Development; falling back to LocalSupportAiFallbackService.");
            return await devFallback.AnalyzeAsync(customerText, cancellationToken);
        }
    }

    private async Task<TicketReasoningOutput> GenerateReasoningWithDevFallbackAsync(
        TicketReasoningInput input,
        CancellationToken cancellationToken)
    {
        try
        {
            return await reasoningClient.GenerateAsync(input, cancellationToken);
        }
        catch (AmazonClientException ex) when (allowDevCredentialFallback && devFallback is not null)
        {
            logger?.LogWarning(
                ex,
                "Amazon Bedrock credentials unavailable in Development; falling back to LocalSupportAiFallbackService.");
            return await devFallback.GenerateAsync(input, cancellationToken);
        }
    }
}
