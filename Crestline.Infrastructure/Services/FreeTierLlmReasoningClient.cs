using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Crestline.Core.Interfaces;
using Crestline.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crestline.Infrastructure.Services;

public sealed class FreeTierLlmReasoningClient(
    HttpClient httpClient,
    IOptions<AiAssistantOptions> aiOptions,
    ILogger<FreeTierLlmReasoningClient> logger) : ITicketReasoningClient
{
    private const string DefaultGroqModel = "llama-3.3-70b-versatile";
    private const string DefaultGeminiModel = "gemini-2.5-flash";

    private readonly AiAssistantOptions _options = aiOptions.Value;

    public async Task<TicketReasoningOutput> GenerateAsync(
        TicketReasoningInput input,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
            throw new InvalidOperationException("AiAssistant API key is not configured.");

        var provider = (_options.Provider ?? string.Empty).Trim().ToLowerInvariant();
        var (systemPrompt, userPrompt) = StructuredTicketResponseParser.BuildPrompts(input);

        return provider switch
        {
            "gemini" => await CallGeminiAsync(systemPrompt, userPrompt, cancellationToken),
            "groq" or "" => await CallGroqAsync(systemPrompt, userPrompt, cancellationToken),
            _ => throw new InvalidOperationException($"Unsupported AI provider '{_options.Provider}'.")
        };
    }

    private async Task<TicketReasoningOutput> CallGroqAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken)
    {
        var model = string.IsNullOrWhiteSpace(_options.Model) ? DefaultGroqModel : _options.Model.Trim();

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.groq.com/openai/v1/chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ApiKey.Trim());
        request.Content = JsonContent.Create(new
        {
            model,
            temperature = 0.2,
            max_tokens = 1200,
            response_format = new { type = "json_object" },
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        });

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Groq API call failed with status {StatusCode}: {Body}", (int)response.StatusCode, body);
            throw new HttpRequestException($"Groq API returned status {(int)response.StatusCode}.");
        }

        using var doc = JsonDocument.Parse(body);
        var rawText = doc.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();

        if (string.IsNullOrWhiteSpace(rawText))
            throw new InvalidOperationException("Groq returned an empty response.");

        var parsed = StructuredTicketResponseParser.ParseStructuredResponse(rawText, logger);
        return new TicketReasoningOutput(
            parsed.Summary,
            parsed.SuggestedResponse,
            parsed.NextBestActions,
            $"groq ({model}) + vader");
    }

    private async Task<TicketReasoningOutput> CallGeminiAsync(
        string systemPrompt,
        string userPrompt,
        CancellationToken cancellationToken)
    {
        var model = string.IsNullOrWhiteSpace(_options.Model) ? DefaultGeminiModel : _options.Model.Trim();
        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Add("x-goog-api-key", _options.ApiKey.Trim());
        request.Content = JsonContent.Create(new
        {
            system_instruction = new
            {
                parts = new[] { new { text = systemPrompt } }
            },
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new[] { new { text = userPrompt } }
                }
            },
            generationConfig = new
            {
                temperature = 0.2,
                maxOutputTokens = 1200,
                responseMimeType = "application/json"
            }
        });

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning("Gemini API call failed with status {StatusCode}: {Body}", (int)response.StatusCode, body);
            throw new HttpRequestException($"Gemini API returned status {(int)response.StatusCode}.");
        }

        using var doc = JsonDocument.Parse(body);
        var rawText = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        if (string.IsNullOrWhiteSpace(rawText))
            throw new InvalidOperationException("Gemini returned an empty response.");

        var parsed = StructuredTicketResponseParser.ParseStructuredResponse(rawText, logger);
        return new TicketReasoningOutput(
            parsed.Summary,
            parsed.SuggestedResponse,
            parsed.NextBestActions,
            $"gemini ({model}) + vader");
    }
}
