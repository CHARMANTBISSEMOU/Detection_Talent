using UltimateTalent.Domain.Common;
using UltimateTalent.Domain.Enums;

namespace UltimateTalent.Domain.Entities;

public class Role
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class User : Entity, IHasUpdatedAt
{
    public string Email { get; set; } = string.Empty;
    /// <summary>E-mail normalisé (majuscules) : sert à garantir l'unicité sans tenir compte de la casse.</summary>
    public string NormalizedEmail { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;

    public int RoleId { get; set; }
    public Role? Role { get; set; }

    public AccountStatus Status { get; set; } = AccountStatus.PendingVerification;
    /// <summary>Badge « compte certifié » (vérification professionnelle complémentaire).</summary>
    public bool IsCertified { get; set; }

    public int FailedLoginCount { get; set; }
    public DateTime? LockoutEndUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public DateTime? EmailVerifiedAtUtc { get; set; }
    public DateTime? LastLoginAtUtc { get; set; }

    public PlayerProfile? PlayerProfile { get; set; }
    public ScoutProfile? ScoutProfile { get; set; }
    public CoachProfile? CoachProfile { get; set; }
    public AgentProfile? AgentProfile { get; set; }
    public ClubProfile? ClubProfile { get; set; }

    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    public bool IsEmailVerified => EmailVerifiedAtUtc.HasValue;

    public bool IsLockedOut(DateTime nowUtc) => LockoutEndUtc.HasValue && LockoutEndUtc.Value > nowUtc;

    /// <summary>Valide l'e-mail. Les comptes professionnels sont activés immédiatement (cahier des charges §4).</summary>
    public void MarkEmailVerified(DateTime nowUtc)
    {
        EmailVerifiedAtUtc = nowUtc;
        if (Status == AccountStatus.PendingVerification)
        {
            Status = AccountStatus.Active;
        }
    }

    public void Suspend()
    {
        if (Status == AccountStatus.Deleted)
        {
            throw new DomainException("Un compte supprimé ne peut pas être suspendu.");
        }
        Status = AccountStatus.Suspended;
    }

    public void Reactivate()
    {
        if (Status != AccountStatus.Suspended)
        {
            throw new DomainException("Seul un compte suspendu peut être réactivé.");
        }
        Status = IsEmailVerified ? AccountStatus.Active : AccountStatus.PendingVerification;
    }

    public void RegisterFailedLogin(DateTime nowUtc, int maxAttempts, TimeSpan lockoutDuration)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= maxAttempts)
        {
            LockoutEndUtc = nowUtc.Add(lockoutDuration);
            FailedLoginCount = 0;
        }
    }

    public void RegisterSuccessfulLogin(DateTime nowUtc)
    {
        FailedLoginCount = 0;
        LockoutEndUtc = null;
        LastLoginAtUtc = nowUtc;
    }
}
