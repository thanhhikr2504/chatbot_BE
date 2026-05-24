using ChatbotApp.Domain.Enums;

namespace ChatbotApp.Application.Interfaces;

public record ChatMessage(MessageRole Role, string Content);

public record ClaudeStreamChunk(string Delta, bool IsDone, int? InputTokens = null, int? OutputTokens = null);

public interface IClaudeApiService
{
    IAsyncEnumerable<ClaudeStreamChunk> StreamChatAsync(
        IEnumerable<ChatMessage> history,
        string? systemPrompt = null,
        CancellationToken cancellationToken = default);

    Task<(string Content, int InputTokens, int OutputTokens)> ChatAsync(
        IEnumerable<ChatMessage> history,
        string? systemPrompt = null,
        CancellationToken cancellationToken = default);
}
