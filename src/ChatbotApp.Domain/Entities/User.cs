using ChatbotApp.Domain.Common;

namespace ChatbotApp.Domain.Entities;

public class User : BaseEntity, IAuditable, ISoftDelete
{
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    public ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();
}
