using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Enums;
using ChatbotApp.Domain.Exceptions;
using ChatbotApp.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ChatbotApp.Infrastructure.Services;

public sealed class ClaudeApiService : IClaudeApiService
{
    public const string HttpClientName = "ClaudeApi";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly ClaudeApiOptions _options;
    private readonly ILogger<ClaudeApiService> _logger;

    public ClaudeApiService(
        HttpClient httpClient,
        IOptions<ClaudeApiOptions> options,
        ILogger<ClaudeApiService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<(string Content, int InputTokens, int OutputTokens)> ChatAsync(
        IEnumerable<ChatMessage> history,
        string? systemPrompt = null,
        CancellationToken cancellationToken = default)
    {
        var request = BuildRequest(history, systemPrompt, stream: false);
        using var httpRequest = CreateHttpRequest(request);

        using var response = await _httpClient.SendAsync(
            httpRequest, HttpCompletionOption.ResponseContentRead, cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        var doc = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var root = doc.RootElement;

        var text = root.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array
            ? string.Concat(content.EnumerateArray()
                .Where(e => e.TryGetProperty("type", out var t) && t.GetString() == "text")
                .Select(e => e.GetProperty("text").GetString()))
            : string.Empty;

        int inputTokens = 0, outputTokens = 0;
        if (root.TryGetProperty("usage", out var usage))
        {
            if (usage.TryGetProperty("input_tokens", out var i)) inputTokens = i.GetInt32();
            if (usage.TryGetProperty("output_tokens", out var o)) outputTokens = o.GetInt32();
        }

        return (text, inputTokens, outputTokens);
    }

    public async IAsyncEnumerable<ClaudeStreamChunk> StreamChatAsync(
        IEnumerable<ChatMessage> history,
        string? systemPrompt = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var request = BuildRequest(history, systemPrompt, stream: true);
        using var httpRequest = CreateHttpRequest(request);

        using var response = await _httpClient.SendAsync(
            httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream, Encoding.UTF8);

        int inputTokens = 0, outputTokens = 0;
        string? currentEvent = null;

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (line is null) break;

            if (line.StartsWith("event:", StringComparison.Ordinal))
            {
                currentEvent = line["event:".Length..].Trim();
                continue;
            }

            if (!line.StartsWith("data:", StringComparison.Ordinal))
                continue;

            var payload = line["data:".Length..].Trim();
            if (string.IsNullOrEmpty(payload)) continue;

            JsonDocument? doc = null;
            try { doc = JsonDocument.Parse(payload); }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Failed to parse SSE payload: {Payload}", payload);
                continue;
            }

            using (doc)
            {
                var root = doc.RootElement;

                switch (currentEvent)
                {
                    case "message_start":
                        if (root.TryGetProperty("message", out var msg) &&
                            msg.TryGetProperty("usage", out var startUsage) &&
                            startUsage.TryGetProperty("input_tokens", out var inTok))
                        {
                            inputTokens = inTok.GetInt32();
                        }
                        break;

                    case "content_block_delta":
                        if (root.TryGetProperty("delta", out var delta) &&
                            delta.TryGetProperty("type", out var deltaType) &&
                            deltaType.GetString() == "text_delta" &&
                            delta.TryGetProperty("text", out var textProp))
                        {
                            var text = textProp.GetString();
                            if (!string.IsNullOrEmpty(text))
                                yield return new ClaudeStreamChunk(text, IsDone: false);
                        }
                        break;

                    case "message_delta":
                        if (root.TryGetProperty("usage", out var deltaUsage) &&
                            deltaUsage.TryGetProperty("output_tokens", out var outTok))
                        {
                            outputTokens = outTok.GetInt32();
                        }
                        break;

                    case "message_stop":
                        yield return new ClaudeStreamChunk(string.Empty, IsDone: true, inputTokens, outputTokens);
                        yield break;

                    case "error":
                        var errorType = root.TryGetProperty("error", out var err) &&
                                        err.TryGetProperty("type", out var t) ? t.GetString() : "unknown";
                        var errorMsg = err.TryGetProperty("message", out var m) ? m.GetString() : "Claude API stream error";
                        throw new ClaudeApiException(errorMsg ?? "Claude API stream error", errorType: errorType);
                }
            }
        }
    }

    private HttpRequestMessage CreateHttpRequest(AnthropicMessagesRequest request)
    {
        var json = JsonSerializer.Serialize(request, JsonOptions);
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, "/v1/messages")
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        httpRequest.Headers.Add("x-api-key", _options.ApiKey);
        httpRequest.Headers.Add("anthropic-version", _options.AnthropicVersion);
        httpRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(
            request.Stream ? "text/event-stream" : "application/json"));

        return httpRequest;
    }

    private AnthropicMessagesRequest BuildRequest(
        IEnumerable<ChatMessage> history,
        string? systemPrompt,
        bool stream)
    {
        var messages = history
            .Where(m => m.Role != MessageRole.System)
            .Select(m => new AnthropicMessage(
                m.Role == MessageRole.Assistant ? "assistant" : "user",
                m.Content))
            .ToList();

        if (messages.Count == 0)
            throw new ClaudeApiException("Cannot send empty conversation to Claude API.");

        return new AnthropicMessagesRequest
        {
            Model = _options.Model,
            MaxTokens = _options.MaxTokens,
            Temperature = _options.Temperature,
            Stream = stream,
            System = systemPrompt,
            Messages = messages
        };
    }

    private async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var status = (int)response.StatusCode;

        string? errorType = null;
        string message = $"Claude API call failed ({status}): {body}";

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var err))
            {
                if (err.TryGetProperty("type", out var t)) errorType = t.GetString();
                if (err.TryGetProperty("message", out var m)) message = m.GetString() ?? message;
            }
        }
        catch (JsonException) { /* keep raw message */ }

        _logger.LogError(
            "Claude API error. Status={Status} Type={Type} Body={Body}",
            status, errorType, body);

        throw response.StatusCode switch
        {
            HttpStatusCode.TooManyRequests =>
                new ClaudeApiException($"Claude API rate limit exceeded: {message}", status, errorType ?? "rate_limit_error"),
            (HttpStatusCode)529 =>
                new ClaudeApiException($"Claude API is overloaded: {message}", status, errorType ?? "overloaded_error"),
            HttpStatusCode.Unauthorized =>
                new ClaudeApiException("Claude API authentication failed. Check ApiKey.", status, errorType ?? "authentication_error"),
            _ => new ClaudeApiException(message, status, errorType)
        };
    }

    private sealed class AnthropicMessagesRequest
    {
        public string Model { get; set; } = string.Empty;
        public int MaxTokens { get; set; }
        public double? Temperature { get; set; }
        public bool Stream { get; set; }
        public string? System { get; set; }
        public List<AnthropicMessage> Messages { get; set; } = new();
    }

    private sealed record AnthropicMessage(string Role, string Content);
}
