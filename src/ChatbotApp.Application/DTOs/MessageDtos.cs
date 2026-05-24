using ChatbotApp.Domain.Enums;

namespace ChatbotApp.Application.DTOs;

public record MessageDto(
    Guid Id,
    Guid ConversationId,
    MessageRole Role,
    string Content,
    int Tokens,
    DateTime CreatedAt);

public record SendMessageRequest(string Content);

public record SendMessageResponse(
    Guid UserMessageId,
    Guid AssistantMessageId,
    string AssistantContent,
    int InputTokens,
    int OutputTokens,
    DateTime CreatedAt);
