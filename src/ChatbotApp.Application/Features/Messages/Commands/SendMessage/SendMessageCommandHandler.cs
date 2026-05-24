using ChatbotApp.Application.DTOs;
using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Enums;
using ChatbotApp.Domain.Exceptions;
using MediatR;

namespace ChatbotApp.Application.Features.Messages.Commands.SendMessage;

public sealed class SendMessageCommandHandler : IRequestHandler<SendMessageCommand, SendMessageResponse>
{
    private const string DefaultSystemPrompt =
        "You are a helpful AI assistant. Provide accurate, concise, and friendly responses.";

    private readonly IConversationRepository _conversations;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IClaudeApiService _claude;

    public SendMessageCommandHandler(
        IConversationRepository conversations,
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        IClaudeApiService claude)
    {
        _conversations = conversations;
        _uow = uow;
        _currentUser = currentUser;
        _claude = claude;
    }

    public async Task<SendMessageResponse> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException();

        var conversation = await _conversations.GetByIdWithMessagesAsync(request.ConversationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Conversation), request.ConversationId);

        if (conversation.UserId != userId)
            throw new ForbiddenAccessException();

        var userMessage = conversation.AddMessage(MessageRole.User, request.Content);

        var history = conversation.Messages
            .OrderBy(m => m.CreatedAt)
            .Select(m => new ChatMessage(m.Role, m.Content))
            .ToList();

        var (assistantContent, inputTokens, outputTokens) =
            await _claude.ChatAsync(history, DefaultSystemPrompt, cancellationToken);

        userMessage.Tokens = inputTokens;
        var assistantMessage = conversation.AddMessage(MessageRole.Assistant, assistantContent, outputTokens);

        if (conversation.Messages.Count(m => m.Role != MessageRole.System) == 2 &&
            string.Equals(conversation.Title, "New Conversation", StringComparison.OrdinalIgnoreCase))
        {
            var derived = request.Content.Length > 50 ? request.Content[..50] + "..." : request.Content;
            conversation.Rename(derived);
        }

        await _uow.SaveChangesAsync(cancellationToken);

        return new SendMessageResponse(
            userMessage.Id,
            assistantMessage.Id,
            assistantContent,
            inputTokens,
            outputTokens,
            assistantMessage.CreatedAt);
    }
}
