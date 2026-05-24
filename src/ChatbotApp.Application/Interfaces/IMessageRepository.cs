using ChatbotApp.Domain.Entities;

namespace ChatbotApp.Application.Interfaces;

public interface IMessageRepository
{
    Task<Message?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Message>> GetByConversationIdAsync(Guid conversationId, CancellationToken cancellationToken = default);
    Task AddAsync(Message message, CancellationToken cancellationToken = default);
    Task AddRangeAsync(IEnumerable<Message> messages, CancellationToken cancellationToken = default);
}
