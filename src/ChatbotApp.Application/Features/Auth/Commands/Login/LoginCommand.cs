using ChatbotApp.Application.DTOs;
using MediatR;

namespace ChatbotApp.Application.Features.Auth.Commands.Login;

public sealed record LoginCommand(string Email, string Password) : IRequest<AuthResponse>;
