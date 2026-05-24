using ChatbotApp.Domain.Enums;

namespace ChatbotApp.Domain.Events;

public sealed record MessageAddedEvent(Guid ConversationId, Guid MessageId, MessageRole Role) : DomainEvent;
