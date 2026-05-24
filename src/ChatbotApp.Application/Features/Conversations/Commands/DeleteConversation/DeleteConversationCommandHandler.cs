using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Exceptions;
using MediatR;

namespace ChatbotApp.Application.Features.Conversations.Commands.DeleteConversation;

public sealed class DeleteConversationCommandHandler : IRequestHandler<DeleteConversationCommand, Unit>
{
    private readonly IConversationRepository _repo;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DeleteConversationCommandHandler(
        IConversationRepository repo,
        IUnitOfWork uow,
        ICurrentUserService currentUser)
    {
        _repo = repo;
        _uow = uow;
        _currentUser = currentUser;
    }

    public async Task<Unit> Handle(DeleteConversationCommand request, CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId ?? throw new UnauthorizedException();

        var conversation = await _repo.GetByIdAsync(request.ConversationId, cancellationToken)
            ?? throw new NotFoundException(nameof(Domain.Entities.Conversation), request.ConversationId);

        if (conversation.UserId != userId)
            throw new ForbiddenAccessException();

        _repo.Remove(conversation);
        await _uow.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
