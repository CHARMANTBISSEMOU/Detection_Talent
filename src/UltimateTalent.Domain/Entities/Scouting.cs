using UltimateTalent.Domain.Common;

namespace UltimateTalent.Domain.Entities;

public class Favorite : Entity
{
    public Guid OwnerUserId { get; set; }
    public User? OwnerUser { get; set; }
    public Guid PlayerProfileId { get; set; }
    public PlayerProfile? PlayerProfile { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class ProspectList : Entity
{
    public Guid OwnerUserId { get; set; }
    public User? OwnerUser { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<ProspectListItem> Items { get; set; } = new List<ProspectListItem>();
}

public class ProspectListItem
{
    public Guid ProspectListId { get; set; }
    public ProspectList? ProspectList { get; set; }
    public Guid PlayerProfileId { get; set; }
    public PlayerProfile? PlayerProfile { get; set; }
    public DateTime AddedAtUtc { get; set; } = DateTime.UtcNow;
}

/// <summary>Note privée : visible uniquement de son auteur.</summary>
public class ScoutingNote : Entity, IHasUpdatedAt
{
    public Guid AuthorUserId { get; set; }
    public User? AuthorUser { get; set; }
    public Guid PlayerProfileId { get; set; }
    public PlayerProfile? PlayerProfile { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}
