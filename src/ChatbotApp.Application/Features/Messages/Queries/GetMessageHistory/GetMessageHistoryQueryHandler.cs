using AutoMapper;
using ChatbotApp.Application.DTOs;
using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Exceptions;
using MediatR;

namespace ChatbotApp.Application.Features.Messages.Queries.GetMessageHistory;

public sealed class GetMessageHistoryQueryHandler
    : IRequestHandler<GetMessageHistoryQuery, IReadOnlyList<MessageDto>>
{
    private readonly IConversationRepository _conversations;
    private readonly IMessageRepository _messages;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;

    public GetMessageHistoryQueryHandler(
        IConversationRepository conversations,
        IMessageRepository messages,
        ICurrentUserService currentUser,
        IMapper mapper)
    {
        _conversations = conversations;
        _messages = messages;
        _currentUser = currentUser;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<MessageDto>> Handle(
        GetMessageHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException();

        var conversation = await _conversations.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Conversation), request.ConversationId);

        if (conversation.UserId != userId)
            throw new ForbiddenAccessException();

        var messages = await _messages.GetByConversationIdAsync(request.ConversationId, cancellationToken);
        return _mapper.Map<List<MessageDto>>(messages);
    }
}
