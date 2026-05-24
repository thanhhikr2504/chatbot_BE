using ChatbotApp.Domain.Common;
using ChatbotApp.Domain.Enums;
using ChatbotApp.Domain.Events;

namespace ChatbotApp.Domain.Entities;

public class Conversation : BaseEntity, IAuditable, ISoftDelete
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public User? User { get; set; }
    public List<Message> Messages { get; set; } = new();

    public static Conversation Create(Guid userId, string title)
    {
        var conversation = new Conversation
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Title = string.IsNullOrWhiteSpace(title) ? "New Conversation" : title.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        conversation.AddDomainEvent(new ConversationCreatedEvent(conversation.Id, userId));
        return conversation;
    }

    public Message AddMessage(MessageRole role, string content, int tokens = 0)
    {
        var message = new Message
        {
            Id = Guid.NewGuid(),
            ConversationId = Id,
            Role = role,
            Content = content,
            Tokens = tokens,
            CreatedAt = DateTime.UtcNow
        };

        Messages.Add(message);
        UpdatedAt = DateTime.UtcNow;

        AddDomainEvent(new MessageAddedEvent(Id, message.Id, role));
        return message;
    }

    public void Rename(string newTitle)
    {
        if (string.IsNullOrWhiteSpace(newTitle))
            return;

        Title = newTitle.Trim();
        UpdatedAt = DateTime.UtcNow;
    }
}
