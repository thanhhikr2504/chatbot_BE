using System.Text;
using ChatbotApp.Application.DTOs;
using ChatbotApp.Application.Features.Messages.Commands.SendMessage;
using ChatbotApp.Application.Features.Messages.Queries.GetMessageHistory;
using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Enums;
using ChatbotApp.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChatbotApp.API.Controllers;

[ApiController]
[Authorize]
[Route("api/conversations/{conversationId:guid}/messages")]
public sealed class MessagesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IConversationRepository _conversations;
    private readonly IMessageRepository _messages;
    private readonly IUnitOfWork _uow;
    private readonly IClaudeApiService _claude;
    private readonly ICurrentUserService _currentUser;

    public MessagesController(
        IMediator mediator,
        IConversationRepository conversations,
        IMessageRepository messages,
        IUnitOfWork uow,
        IClaudeApiService claude,
        ICurrentUserService currentUser)
    {
        _mediator = mediator;
        _conversations = conversations;
        _messages = messages;
        _uow = uow;
        _claude = claude;
        _currentUser = currentUser;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MessageDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MessageDto>>> GetHistory(
        Guid conversationId,
        CancellationToken cancellationToken)
    {
        var history = await _mediator.Send(new GetMessageHistoryQuery(conversationId), cancellationToken);
        return Ok(history);
    }

    [HttpPost]
    [ProducesResponseType(typeof(SendMessageResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<SendMessageResponse>> Send(
        Guid conversationId,
        [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _mediator.Send(
            new SendMessageCommand(conversationId, request.Content),
            cancellationToken);
        return Ok(response);
    }

    [HttpPost("stream")]
    public async Task Stream(
        Guid conversationId,
        [FromBody] SendMessageRequest request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException();

        var conversation = await _conversations.GetByIdWithMessagesAsync(conversationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Conversation), conversationId);

        if (conversation.UserId != userId)
            throw new ForbiddenAccessException();

        Response.Headers.Append("Content-Type", "text/event-stream");
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("X-Accel-Buffering", "no");

        var userMessage = conversation.AddMessage(MessageRole.User, request.Content);

        var history = conversation.Messages
            .OrderBy(m => m.CreatedAt)
            .Select(m => new ChatMessage(m.Role, m.Content))
            .ToList();

        var assistantText = new StringBuilder();
        int inputTokens = 0, outputTokens = 0;

        await WriteSseAsync("start", new { userMessageId = userMessage.Id }, cancellationToken);

        await foreach (var chunk in _claude.StreamChatAsync(history, cancellationToken: cancellationToken))
        {
            if (chunk.IsDone)
            {
                inputTokens = chunk.InputTokens ?? inputTokens;
                outputTokens = chunk.OutputTokens ?? outputTokens;
                break;
            }

            assistantText.Append(chunk.Delta);
            await WriteSseAsync("delta", new { text = chunk.Delta }, cancellationToken);
        }

        userMessage.Tokens = inputTokens;
        var assistantMessage = conversation.AddMessage(
            MessageRole.Assistant, assistantText.ToString(), outputTokens);

        await _uow.SaveChangesAsync(cancellationToken);

        await WriteSseAsync("done", new
        {
            assistantMessageId = assistantMessage.Id,
            inputTokens,
            outputTokens
        }, cancellationToken);
    }

    private async Task WriteSseAsync(string eventName, object data, CancellationToken cancellationToken)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(data);
        await Response.WriteAsync($"event: {eventName}\n", cancellationToken);
        await Response.WriteAsync($"data: {json}\n\n", cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
    }
}
