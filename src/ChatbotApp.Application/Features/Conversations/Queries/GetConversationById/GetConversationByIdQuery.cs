using ChatbotApp.Application.DTOs;
using MediatR;

namespace ChatbotApp.Application.Features.Conversations.Queries.GetConversationById;

public sealed record GetConversationByIdQuery(Guid ConversationId) : IRequest<ConversationDetailDto>;
