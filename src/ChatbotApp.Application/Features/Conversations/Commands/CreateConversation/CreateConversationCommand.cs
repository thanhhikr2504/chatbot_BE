using ChatbotApp.Application.DTOs;
using MediatR;

namespace ChatbotApp.Application.Features.Conversations.Commands.CreateConversation;

public sealed record CreateConversationCommand(string Title) : IRequest<CreateConversationResponse>;
