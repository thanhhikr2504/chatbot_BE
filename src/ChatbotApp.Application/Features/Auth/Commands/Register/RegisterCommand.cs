using ChatbotApp.Application.DTOs;
using MediatR;

namespace ChatbotApp.Application.Features.Auth.Commands.Register;

public sealed record RegisterCommand(string Email, string Password) : IRequest<AuthResponse>;
