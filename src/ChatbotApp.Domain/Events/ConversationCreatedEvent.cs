namespace ChatbotApp.Domain.Events;

public sealed record ConversationCreatedEvent(Guid ConversationId, Guid UserId) : DomainEvent;
