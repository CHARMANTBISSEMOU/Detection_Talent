using UltimateTalent.Domain.Common;
using UltimateTalent.Domain.Enums;

namespace UltimateTalent.Domain.Entities;

/// <summary>Métadonnées d'un média. Le fichier est stocké hors base ; seule la clé de stockage est conservée ici.</summary>
public class Media : Entity, IHasUpdatedAt
{
    public Guid PlayerProfileId { get; set; }
    public PlayerProfile? PlayerProfile { get; set; }

    public MediaType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    /// <summary>Club, compétition ou contexte.</summary>
    public string Context { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    /// <summary>Empreinte SHA-256 (hexadécimal) : détection de doublons et contrôle d'intégrité.</summary>
    public string Sha256 { get; set; } = string.Empty;

    public MediaStatus Status { get; set; } = MediaStatus.Visible;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
}
