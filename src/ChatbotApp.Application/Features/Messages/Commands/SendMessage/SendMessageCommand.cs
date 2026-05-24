using ChatbotApp.Application.DTOs;
using MediatR;

namespace ChatbotApp.Application.Features.Messages.Commands.SendMessage;

public sealed record SendMessageCommand(Guid ConversationId, string Content) : IRequest<SendMessageResponse>;
