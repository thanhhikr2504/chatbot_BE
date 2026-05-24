using AutoMapper;
using ChatbotApp.Application.DTOs;
using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Exceptions;
using MediatR;

namespace ChatbotApp.Application.Features.Conversations.Queries.GetConversations;

public sealed class GetConversationsQueryHandler
    : IRequestHandler<GetConversationsQuery, IReadOnlyList<ConversationDto>>
{
    private readonly IConversationRepository _repo;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;

    public GetConversationsQueryHandler(
        IConversationRepository repo,
        ICurrentUserService currentUser,
        IMapper mapper)
    {
        _repo = repo;
        _currentUser = currentUser;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<ConversationDto>> Handle(
        GetConversationsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException();
        var conversations = await _repo.GetByUserIdAsync(userId, cancellationToken);
        return _mapper.Map<List<ConversationDto>>(conversations);
    }
}
