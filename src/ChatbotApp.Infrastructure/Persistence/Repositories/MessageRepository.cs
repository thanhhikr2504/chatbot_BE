using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChatbotApp.Infrastructure.Persistence.Repositories;

public sealed class MessageRepository : IMessageRepository
{
    private readonly AppDbContext _db;

    public MessageRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Message?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Messages.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Message>> GetByConversationIdAsync(
        Guid conversationId,
        CancellationToken cancellationToken = default) =>
        await _db.Messages
            .Where(m => m.ConversationId == conversationId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Message message, CancellationToken cancellationToken = default) =>
        await _db.Messages.AddAsync(message, cancellationToken);

    public async Task AddRangeAsync(IEnumerable<Message> messages, CancellationToken cancellationToken = default) =>
        await _db.Messages.AddRangeAsync(messages, cancellationToken);
}
