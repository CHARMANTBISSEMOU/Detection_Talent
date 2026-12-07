using UltimateTalent.Domain.Common;
using UltimateTalent.Domain.Enums;

namespace UltimateTalent.Domain.Entities;

public class PlayerProfile : Entity, IHasUpdatedAt
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    // Informations personnelles
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    /// <summary>Clé de stockage de la photo de profil (jamais le fichier lui-même).</summary>
    public string? ProfilePhotoPath { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public string Nationality { get; set; } = string.Empty;
    public string CountryOfResidence { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public int? HeightCm { get; set; }
    public int? WeightKg { get; set; }
    public Foot PreferredFoot { get; set; } = Foot.Unspecified;

    // Informations footballistiques
    public PlayerPosition PrimaryPosition { get; set; } = PlayerPosition.Unspecified;
    public PlayerPosition SecondaryPosition { get; set; } = PlayerPosition.Unspecified;
    public string CurrentClub { get; set; } = string.Empty;
    public string PreviousClub { get; set; } = string.Empty;
    public string AgeCategory { get; set; } = string.Empty;
    public CompetitionLevel CompetitionLevel { get; set; } = CompetitionLevel.Unspecified;
    public int? ShirtNumber { get; set; }
    public string Bio { get; set; } = string.Empty;
    public List<string> Languages { get; set; } = new();

    // Visibilité et protection des mineurs
    public bool IsPublic { get; set; }
    public string? GuardianEmail { get; set; }
    public DateTime? ParentalConsentAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<PlayerStatistics> Statistics { get; set; } = new List<PlayerStatistics>();
    public ICollection<Media> MediaItems { get; set; } = new List<Media>();

    public int GetAge(DateOnly today)
    {
        var age = today.Year - DateOfBirth.Year;
        if (DateOfBirth > today.AddYears(-age))
        {
            age--;
        }
        return age;
    }

    public bool IsMinor(DateOnly today) => GetAge(today) < 18;

    /// <summary>Un profil mineur n'est visible des professionnels qu'avec le consentement parental enregistré.</summary>
    public bool CanBeListedPublicly(DateOnly today) =>
        IsPublic && (!IsMinor(today) || ParentalConsentAtUtc.HasValue);

    /// <summary>Indicateur de complétude (0 à 100) : 16 champs du profil + au moins un média + au moins une statistique.</summary>
    public int CompletenessPercent(bool hasMedia, bool hasStatistics)
    {
        var checks = new[]
        {
            !string.IsNullOrWhiteSpace(FirstName),
            !string.IsNullOrWhiteSpace(LastName),
            !string.IsNullOrWhiteSpace(ProfilePhotoPath),
            !string.IsNullOrWhiteSpace(Nationality),
            !string.IsNullOrWhiteSpace(CountryOfResidence),
            !string.IsNullOrWhiteSpace(City),
            HeightCm.HasValue,
            WeightKg.HasValue,
            PreferredFoot != Foot.Unspecified,
            PrimaryPosition != PlayerPosition.Unspecified,
            !string.IsNullOrWhiteSpace(CurrentClub),
            !string.IsNullOrWhiteSpace(AgeCategory),
            CompetitionLevel != CompetitionLevel.Unspecified,
            ShirtNumber.HasValue,
            !string.IsNullOrWhiteSpace(Bio),
            Languages.Count > 0,
            hasMedia,
            hasStatistics
        };
        var filled = checks.Count(c => c);
        return (int)Math.Round(100.0 * filled / checks.Length);
    }
}

public class PlayerStatistics : Entity
{
    public Guid PlayerProfileId { get; set; }
    public PlayerProfile? PlayerProfile { get; set; }

    /// <summary>Saison, ex. « 2025/2026 ».</summary>
    public string Season { get; set; } = string.Empty;
    public int MatchesPlayed { get; set; }
    public int MinutesPlayed { get; set; }
    public int Goals { get; set; }
    public int Assists { get; set; }
    /// <summary>Gardiens uniquement.</summary>
    public int CleanSheets { get; set; }
    public int Saves { get; set; }
    public int YellowCards { get; set; }
    public int RedCards { get; set; }
}
