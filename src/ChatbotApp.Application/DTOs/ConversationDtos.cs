namespace ChatbotApp.Application.DTOs;

public record ConversationDto(
    Guid Id,
    string Title,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    int MessageCount);

public record ConversationDetailDto(
    Guid Id,
    string Title,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<MessageDto> Messages);

public record CreateConversationRequest(string Title);
public record CreateConversationResponse(Guid Id, string Title, DateTime CreatedAt);
