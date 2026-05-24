using ChatbotApp.Domain.Entities;

namespace ChatbotApp.Application.Interfaces;

public interface IJwtService
{
    string GenerateToken(User user);
    DateTime GetExpiry();
}
