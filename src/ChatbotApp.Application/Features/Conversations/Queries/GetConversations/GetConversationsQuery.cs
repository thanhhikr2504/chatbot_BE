using ChatbotApp.Application.DTOs;
using MediatR;

namespace ChatbotApp.Application.Features.Conversations.Queries.GetConversations;

public sealed record GetConversationsQuery : IRequest<IReadOnlyList<ConversationDto>>;
