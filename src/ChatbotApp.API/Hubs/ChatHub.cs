using System.Text;
using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Enums;
using ChatbotApp.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ChatbotApp.API.Hubs;

[Authorize]
public sealed class ChatHub : Hub<IChatClient>
{
    private readonly IConversationRepository _conversations;
    private readonly IUnitOfWork _uow;
    private readonly IClaudeApiService _claude;
    private readonly ICurrentUserService _currentUser;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(
        IConversationRepository conversations,
        IUnitOfWork uow,
        IClaudeApiService claude,
        ICurrentUserService currentUser,
        ILogger<ChatHub> logger)
    {
        _conversations = conversations;
        _uow = uow;
        _claude = claude;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task JoinConversation(Guid conversationId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(conversationId));
    }

    public async Task LeaveConversation(Guid conversationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(conversationId));
    }

    public async Task SendMessage(Guid conversationId, string content, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException();

        if (string.IsNullOrWhiteSpace(content))
            throw new ValidationException(nameof(content), "Content cannot be empty.");

        var conversation = await _conversations.GetByIdWithMessagesAsync(conversationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Conversation), conversationId);

        if (conversation.UserId != userId)
            throw new ForbiddenAccessException();

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(conversationId));

        var userMessage = conversation.AddMessage(MessageRole.User, content);
        var group = Clients.Group(GroupName(conversationId));

        await group.MessageStarted(userMessage.Id);

        var history = conversation.Messages
            .OrderBy(m => m.CreatedAt)
            .Select(m => new ChatMessage(m.Role, m.Content))
            .ToList();

        var sb = new StringBuilder();
        int inputTokens = 0, outputTokens = 0;

        try
        {
            await foreach (var chunk in _claude.StreamChatAsync(history, cancellationToken: cancellationToken))
            {
                if (chunk.IsDone)
                {
                    inputTokens = chunk.InputTokens ?? inputTokens;
                    outputTokens = chunk.OutputTokens ?? outputTokens;
                    break;
                }

                sb.Append(chunk.Delta);
                await group.MessageDelta(userMessage.Id, chunk.Delta);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Streaming failed for conversation {ConversationId}", conversationId);
            await group.MessageFailed(userMessage.Id, ex.Message);
            throw;
        }

        userMessage.Tokens = inputTokens;
        var assistantMessage = conversation.AddMessage(MessageRole.Assistant, sb.ToString(), outputTokens);

        await _uow.SaveChangesAsync(cancellationToken);

        await group.MessageCompleted(assistantMessage.Id, sb.ToString(), inputTokens, outputTokens);
    }

    private static string GroupName(Guid conversationId) => $"conversation:{conversationId}";
}

public interface IChatClient
{
    Task MessageStarted(Guid userMessageId);
    Task MessageDelta(Guid userMessageId, string delta);
    Task MessageCompleted(Guid assistantMessageId, string content, int inputTokens, int outputTokens);
    Task MessageFailed(Guid userMessageId, string error);
}
