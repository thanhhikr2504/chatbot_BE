using ChatbotApp.Application.Interfaces;
using ChatbotApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ChatbotApp.Infrastructure.Persistence.Repositories;

public sealed class ConversationRepository : IConversationRepository
{
    private readonly AppDbContext _db;

    public ConversationRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Conversation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Conversations.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Conversation?> GetByIdWithMessagesAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.Conversations
            .Include(c => c.Messages.OrderBy(m => m.CreatedAt))
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Conversation>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await _db.Conversations
            .Where(c => c.UserId == userId)
            .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Conversation conversation, CancellationToken cancellationToken = default) =>
        await _db.Conversations.AddAsync(conversation, cancellationToken);

    public void Update(Conversation conversation) => _db.Conversations.Update(conversation);

    public void Remove(Conversation conversation) => _db.Conversations.Remove(conversation);
}
