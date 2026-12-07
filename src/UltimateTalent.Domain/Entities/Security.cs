using UltimateTalent.Domain.Common;
using UltimateTalent.Domain.Enums;

namespace UltimateTalent.Domain.Entities;

/// <summary>Code à six chiffres : seule son empreinte est stockée.</summary>
public class EmailVerification : Entity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
    public int Attempts { get; set; }

    public bool CanAttempt(DateTime nowUtc, int maxAttempts) =>
        ConsumedAtUtc is null && ExpiresAtUtc > nowUtc && Attempts < maxAttempts;
}

public class PasswordResetToken : Entity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? UsedAtUtc { get; set; }

    public bool IsUsable(DateTime nowUtc) => UsedAtUtc is null && ExpiresAtUtc > nowUtc;
}

/// <summary>Jeton de renouvellement (rotation à chaque usage). Seule l'empreinte est stockée.</summary>
public class RefreshToken : Entity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
    public Guid? ReplacedByTokenId { get; set; }
    public string? CreatedByIp { get; set; }

    public bool IsActive(DateTime nowUtc) => RevokedAtUtc is null && ExpiresAtUtc > nowUtc;
}

public class Report : Entity
{
    public Guid? ReporterUserId { get; set; }
    public User? ReporterUser { get; set; }
    public ReportTargetType TargetType { get; set; }
    public Guid TargetId { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public ReportStatus Status { get; set; } = ReportStatus.Open;
    public Guid? ResolvedByUserId { get; set; }
    public User? ResolvedByUser { get; set; }
    public string ResolutionNote { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAtUtc { get; set; }
}

/// <summary>Journal d'audit en ajout seul (jamais modifié ni supprimé par l'application).</summary>
public class AuditLog
{
    public long Id { get; set; }
    public Guid? ActorUserId { get; set; }
    public User? ActorUser { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    /// <summary>JSON valide obligatoire (colonne jsonb).</summary>
    public string DetailsJson { get; set; } = "{}";
    public string? IpAddress { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
