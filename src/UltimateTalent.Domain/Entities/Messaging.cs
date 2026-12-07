using UltimateTalent.Domain.Common;
using UltimateTalent.Domain.Enums;

namespace UltimateTalent.Domain.Entities;

public class Conversation : Entity
{
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastMessageAtUtc { get; set; }
    public ICollection<ConversationParticipant> Participants { get; set; } = new List<ConversationParticipant>();
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}

public class ConversationParticipant
{
    public Guid ConversationId { get; set; }
    public Conversation? Conversation { get; set; }
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public DateTime JoinedAtUtc { get; set; } = DateTime.UtcNow;
    /// <summary>Statut de lecture : tout message envoyé avant cette date est lu par ce participant.</summary>
    public DateTime? LastReadAtUtc { get; set; }
}

public class Message : Entity
{
    public Guid ConversationId { get; set; }
    public Conversation? Conversation { get; set; }
    public Guid SenderUserId { get; set; }
    public User? SenderUser { get; set; }
    public string Body { get; set; } = string.Empty;
    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
}

public class Notification : Entity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public NotificationType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public Guid? RelatedEntityId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAtUtc { get; set; }
}
