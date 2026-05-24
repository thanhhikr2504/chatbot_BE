using ChatbotApp.Application.DTOs;
using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Entities;
using ChatbotApp.Domain.Exceptions;
using MediatR;

namespace ChatbotApp.Application.Features.Conversations.Commands.CreateConversation;

public sealed class CreateConversationCommandHandler
    : IRequestHandler<CreateConversationCommand, CreateConversationResponse>
{
    private readonly IConversationRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public CreateConversationCommandHandler(
        IConversationRepository repo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _repo = repo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<CreateConversationResponse> Handle(
        CreateConversationCommand request,
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException();

        var conversation = Conversation.Create(userId, request.Title);

        await _repo.AddAsync(conversation, cancellationToken);
        await _uow.SaveChangesAsync(cancellationToken);

        return new CreateConversationResponse(conversation.Id, conversation.Title, conversation.CreatedAt);
    }
}
