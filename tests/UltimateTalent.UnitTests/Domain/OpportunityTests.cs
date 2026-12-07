using UltimateTalent.Domain.Common;
using UltimateTalent.Domain.Entities;
using UltimateTalent.Domain.Enums;

namespace UltimateTalent.UnitTests.Domain;

public class OpportunityTests
{
    private static readonly DateOnly Today = new(2026, 6, 1);
    private static readonly DateTime Now = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

    private static PlayerProfile Player() => new()
    {
        DateOfBirth = new DateOnly(2009, 3, 1), // 17 ans
        PrimaryPosition = PlayerPosition.Striker,
        SecondaryPosition = PlayerPosition.RightWinger
    };

    private static Opportunity OpenOffer() => new()
    {
        Status = OpportunityStatus.Open,
        MinAge = 15,
        MaxAge = 18,
        Position = PlayerPosition.Striker,
        DeadlineUtc = Now.AddDays(10)
    };

    [Fact]
    public void Eligible_WhenAllConditionsMet()
    {
        Assert.True(OpenOffer().IsEligible(Player(), Today, Now, out var reason));
        Assert.Null(reason);
    }

    [Fact]
    public void NotEligible_WhenOfferNotOpen()
    {
        var offer = OpenOffer();
        offer.Status = OpportunityStatus.Closed;
        Assert.False(offer.IsEligible(Player(), Today, Now, out var reason));
        Assert.NotNull(reason);
    }

    [Fact]
    public void NotEligible_WhenDeadlinePassed()
    {
        var offer = OpenOffer();
        offer.DeadlineUtc = Now.AddDays(-1);
        Assert.False(offer.IsEligible(Player(), Today, Now, out _));
    }

    [Fact]
    public void NotEligible_WhenTooOld_OrTooYoung()
    {
        var offer = OpenOffer();
        offer.MaxAge = 16;
        Assert.False(offer.IsEligible(Player(), Today, Now, out _));

        offer.MaxAge = 18;
        offer.MinAge = 18;
        Assert.False(offer.IsEligible(Player(), Today, Now, out _));
    }

    [Fact]
    public void Position_MatchesSecondaryPosition()
    {
        var offer = OpenOffer();
        offer.Position = PlayerPosition.RightWinger;
        Assert.True(offer.IsEligible(Player(), Today, Now, out _));
    }

    [Fact]
    public void NotEligible_WhenPositionDiffers()
    {
        var offer = OpenOffer();
        offer.Position = PlayerPosition.Goalkeeper;
        Assert.False(offer.IsEligible(Player(), Today, Now, out _));
    }

    [Fact]
    public void AnyPosition_WhenUnspecified()
    {
        var offer = OpenOffer();
        offer.Position = PlayerPosition.Unspecified;
        Assert.True(offer.IsEligible(Player(), Today, Now, out _));
    }
}

public class OpportunityApplicationTests
{
    private static readonly DateTime Now = new(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void NewApplication_IsSent()
    {
        Assert.Equal(ApplicationStatus.Sent, new OpportunityApplication().Status);
    }

    [Fact]
    public void ValidFlow_SentViewedAccepted()
    {
        var app = new OpportunityApplication();
        app.ChangeStatus(ApplicationStatus.Viewed, Now);
        app.ChangeStatus(ApplicationStatus.Accepted, Now.AddHours(1));
        Assert.Equal(ApplicationStatus.Accepted, app.Status);
        Assert.Equal(Now.AddHours(1), app.StatusChangedAtUtc);
    }

    [Fact]
    public void SentCannotBeAcceptedDirectly()
    {
        var app = new OpportunityApplication();
        Assert.Throws<DomainException>(() => app.ChangeStatus(ApplicationStatus.Accepted, Now));
    }

    [Fact]
    public void FinalStatesAreTerminal()
    {
        var app = new OpportunityApplication();
        app.ChangeStatus(ApplicationStatus.Withdrawn, Now);
        Assert.Throws<DomainException>(() => app.ChangeStatus(ApplicationStatus.Viewed, Now));
    }
}
