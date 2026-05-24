using AutoMapper;
using ChatbotApp.Application.DTOs;
using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Exceptions;
using MediatR;

namespace ChatbotApp.Application.Features.Conversations.Queries.GetConversationById;

public sealed class GetConversationByIdQueryHandler
    : IRequestHandler<GetConversationByIdQuery, ConversationDetailDto>
{
    private readonly IConversationRepository _repo;
    private readonly ICurrentUserService _currentUser;
    private readonly IMapper _mapper;

    public GetConversationByIdQueryHandler(
        IConversationRepository repo,
        ICurrentUserService currentUser,
        IMapper mapper)
    {
        _repo = repo;
        _currentUser = currentUser;
        _mapper = mapper;
    }

    public async Task<ConversationDetailDto> Handle(
        GetConversationByIdQuery request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException();

        var conversation = await _repo.GetByIdWithMessagesAsync(request.ConversationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Conversation), request.ConversationId);

        if (conversation.UserId != userId)
            throw new ForbiddenAccessException();

        return _mapper.Map<ConversationDetailDto>(conversation);
    }
}
