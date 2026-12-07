using UltimateTalent.Domain.Entities;
using UltimateTalent.Domain.Enums;

namespace UltimateTalent.UnitTests.Domain;

public class PlayerProfileTests
{
    private static PlayerProfile FullProfile() => new()
    {
        FirstName = "Amine",
        LastName = "Benali",
        ProfilePhotoPath = "profiles/amine.jpg",
        DateOfBirth = new DateOnly(2008, 6, 15),
        Nationality = "Maroc",
        CountryOfResidence = "France",
        City = "Lyon",
        HeightCm = 178,
        WeightKg = 70,
        PreferredFoot = Foot.Right,
        PrimaryPosition = PlayerPosition.Striker,
        CurrentClub = "FC Exemple",
        AgeCategory = "U18",
        CompetitionLevel = CompetitionLevel.Regional,
        ShirtNumber = 9,
        Bio = "Attaquant rapide.",
        Languages = new List<string> { "fr", "ar" }
    };

    [Fact]
    public void GetAge_BeforeAndOnBirthday()
    {
        var p = new PlayerProfile { DateOfBirth = new DateOnly(2008, 6, 15) };
        Assert.Equal(17, p.GetAge(new DateOnly(2026, 6, 14)));
        Assert.Equal(18, p.GetAge(new DateOnly(2026, 6, 15)));
    }

    [Fact]
    public void IsMinor_TrueUnder18_FalseAt18()
    {
        var p = new PlayerProfile { DateOfBirth = new DateOnly(2008, 6, 15) };
        Assert.True(p.IsMinor(new DateOnly(2026, 6, 14)));
        Assert.False(p.IsMinor(new DateOnly(2026, 6, 15)));
    }

    [Fact]
    public void Completeness_EmptyProfile_IsZero()
    {
        Assert.Equal(0, new PlayerProfile().CompletenessPercent(false, false));
    }

    [Fact]
    public void Completeness_FullProfile_IsOneHundred()
    {
        Assert.Equal(100, FullProfile().CompletenessPercent(true, true));
    }

    [Fact]
    public void Completeness_FullProfileWithoutMediaNorStats_IsNotOneHundred()
    {
        // 16 champs sur 18 critères = 89 %
        Assert.Equal(89, FullProfile().CompletenessPercent(false, false));
    }

    [Fact]
    public void Completeness_OnlyNames_IsEleven()
    {
        var p = new PlayerProfile { FirstName = "A", LastName = "B" };
        Assert.Equal(11, p.CompletenessPercent(false, false)); // 2/18
    }

    [Fact]
    public void MinorWithoutParentalConsent_IsNotListedPublicly()
    {
        var today = new DateOnly(2026, 6, 1);
        var p = FullProfile();
        p.IsPublic = true;
        Assert.False(p.CanBeListedPublicly(today));

        p.ParentalConsentAtUtc = DateTime.UtcNow;
        Assert.True(p.CanBeListedPublicly(today));
    }

    [Fact]
    public void AdultPublicProfile_IsListed_ButPrivateOneIsNot()
    {
        var today = new DateOnly(2026, 6, 1);
        var p = FullProfile();
        p.DateOfBirth = new DateOnly(1995, 1, 1);
        p.IsPublic = true;
        Assert.True(p.CanBeListedPublicly(today));
        p.IsPublic = false;
        Assert.False(p.CanBeListedPublicly(today));
    }
}
