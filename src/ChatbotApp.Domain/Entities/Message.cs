using ChatbotApp.Domain.Common;
using ChatbotApp.Domain.Enums;

namespace ChatbotApp.Domain.Entities;

public class Message : BaseEntity
{
    public Guid ConversationId { get; set; }
    public MessageRole Role { get; set; }
    public string Content { get; set; } = string.Empty;
    public int Tokens { get; set; }
    public DateTime CreatedAt { get; set; }

    public Conversation? Conversation { get; set; }
}
