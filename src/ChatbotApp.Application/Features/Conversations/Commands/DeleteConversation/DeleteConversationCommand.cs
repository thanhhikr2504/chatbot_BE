using MediatR;

namespace ChatbotApp.Application.Features.Conversations.Commands.DeleteConversation;

public sealed record DeleteConversationCommand(Guid ConversationId) : IRequest<Unit>;
