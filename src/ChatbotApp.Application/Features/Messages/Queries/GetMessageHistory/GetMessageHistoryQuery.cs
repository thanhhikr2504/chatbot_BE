using ChatbotApp.Application.DTOs;
using MediatR;

namespace ChatbotApp.Application.Features.Messages.Queries.GetMessageHistory;

public sealed record GetMessageHistoryQuery(Guid ConversationId) : IRequest<IReadOnlyList<MessageDto>>;
