using MediatR;

namespace ChatbotApp.Domain.Events;

public abstract record DomainEvent : INotification
{
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
}
