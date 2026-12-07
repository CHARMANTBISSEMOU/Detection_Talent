using UltimateTalent.Domain.Common;
using UltimateTalent.Domain.Enums;

namespace UltimateTalent.Domain.Entities;

public class Opportunity : Entity, IHasUpdatedAt
{
    public Guid PublisherUserId { get; set; }
    public User? Publisher { get; set; }
    public Guid? ClubProfileId { get; set; }
    public ClubProfile? ClubProfile { get; set; }

    public OpportunityType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string OrganizationName { get; set; } = string.Empty;
    /// <summary>Unspecified = tous les postes.</summary>
    public PlayerPosition Position { get; set; } = PlayerPosition.Unspecified;
    public int? MinAge { get; set; }
    public int? MaxAge { get; set; }
    public string Country { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string SelectionCriteria { get; set; } = string.Empty;
    public DateTime PublishedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DeadlineUtc { get; set; }
    public OpportunityStatus Status { get; set; } = OpportunityStatus.Draft;
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<OpportunityApplication> Applications { get; set; } = new List<OpportunityApplication>();

    /// <summary>Un joueur peut postuler seulement si l'offre est ouverte et que son profil répond aux conditions.</summary>
    public bool IsEligible(PlayerProfile player, DateOnly today, DateTime nowUtc, out string? reason)
    {
        if (Status != OpportunityStatus.Open)
        {
            reason = "L'offre n'est pas ouverte aux candidatures.";
            return false;
        }

        if (DeadlineUtc.HasValue && DeadlineUtc.Value < nowUtc)
        {
            reason = "La date limite de candidature est dépassée.";
            return false;
        }

        var age = player.GetAge(today);
        if (MinAge.HasValue && age < MinAge.Value)
        {
            reason = $"Âge minimum requis : {MinAge.Value} ans.";
            return false;
        }

        if (MaxAge.HasValue && age > MaxAge.Value)
        {
            reason = $"Âge maximum autorisé : {MaxAge.Value} ans.";
            return false;
        }

        if (Position != PlayerPosition.Unspecified &&
            player.PrimaryPosition != Position &&
            player.SecondaryPosition != Position)
        {
            reason = "Le poste du joueur ne correspond pas au poste recherché.";
            return false;
        }

        reason = null;
        return true;
    }
}

public class OpportunityApplication : Entity
{
    public Guid OpportunityId { get; set; }
    public Opportunity? Opportunity { get; set; }
    public Guid PlayerProfileId { get; set; }
    public PlayerProfile? PlayerProfile { get; set; }

    public string CoverMessage { get; set; } = string.Empty;
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Sent;
    public DateTime AppliedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime StatusChangedAtUtc { get; set; } = DateTime.UtcNow;

    public bool CanTransitionTo(ApplicationStatus next) => (Status, next) switch
    {
        (ApplicationStatus.Sent, ApplicationStatus.Viewed) => true,
        (ApplicationStatus.Sent, ApplicationStatus.Withdrawn) => true,
        (ApplicationStatus.Viewed, ApplicationStatus.Accepted) => true,
        (ApplicationStatus.Viewed, ApplicationStatus.Rejected) => true,
        (ApplicationStatus.Viewed, ApplicationStatus.Withdrawn) => true,
        _ => false
    };

    public void ChangeStatus(ApplicationStatus next, DateTime nowUtc)
    {
        if (!CanTransitionTo(next))
        {
            throw new DomainException($"Transition de candidature invalide : {Status} -> {next}.");
        }
        Status = next;
        StatusChangedAtUtc = nowUtc;
    }
}

/// <summary>Proposition de recrutement, d'essai ou de représentation envoyée à un joueur.</summary>
public class Proposal : Entity
{
    public Guid SenderUserId { get; set; }
    public User? SenderUser { get; set; }
    public Guid PlayerProfileId { get; set; }
    public PlayerProfile? PlayerProfile { get; set; }

    public ProposalType Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public ProposalStatus Status { get; set; } = ProposalStatus.Pending;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? RespondedAtUtc { get; set; }
}
