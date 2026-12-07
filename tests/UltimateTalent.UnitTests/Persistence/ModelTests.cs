using Microsoft.EntityFrameworkCore;
using UltimateTalent.Domain.Entities;
using UltimateTalent.Infrastructure.Persistence;

namespace UltimateTalent.UnitTests.Persistence;

/// <summary>Vérifie la structure du modèle EF Core sans connexion à PostgreSQL.</summary>
public class ModelTests
{
    private static UltimateTalentDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<UltimateTalentDbContext>()
            .UseNpgsql("Host=localhost;Database=model_test;Username=model_test")
            .Options;
        return new UltimateTalentDbContext(options);
    }

    private static bool HasUniqueIndexOn(Type entity, params string[] properties)
    {
        using var context = CreateContext();
        var entityType = context.Model.FindEntityType(entity)!;
        return entityType.GetIndexes().Any(i =>
            i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(properties));
    }

    [Fact]
    public void AllRequiredEntitiesAreMapped()
    {
        using var context = CreateContext();
        var expected = new[]
        {
            typeof(User), typeof(Role), typeof(PlayerProfile), typeof(ScoutProfile), typeof(CoachProfile),
            typeof(AgentProfile), typeof(ClubProfile), typeof(Media), typeof(PlayerStatistics), typeof(Favorite),
            typeof(ScoutingNote), typeof(Opportunity), typeof(OpportunityApplication), typeof(Conversation),
            typeof(ConversationParticipant), typeof(Message), typeof(Notification), typeof(EmailVerification),
            typeof(PasswordResetToken), typeof(Report), typeof(AuditLog), typeof(RefreshToken),
            typeof(Proposal), typeof(ProspectList), typeof(ProspectListItem)
        };
        foreach (var type in expected)
        {
            Assert.NotNull(context.Model.FindEntityType(type));
        }
    }

    [Fact]
    public void UserEmailIsUnique() => Assert.True(HasUniqueIndexOn(typeof(User), "NormalizedEmail"));

    [Fact]
    public void FavoriteIsUniquePerOwnerAndPlayer() =>
        Assert.True(HasUniqueIndexOn(typeof(Favorite), "OwnerUserId", "PlayerProfileId"));

    [Fact]
    public void ApplicationIsUniquePerOpportunityAndPlayer() =>
        Assert.True(HasUniqueIndexOn(typeof(OpportunityApplication), "OpportunityId", "PlayerProfileId"));

    [Fact]
    public void OneProfilePerUser() => Assert.True(HasUniqueIndexOn(typeof(PlayerProfile), "UserId"));

    [Fact]
    public void MessageSenderIsNotDeletedInCascade()
    {
        using var context = CreateContext();
        var fk = context.Model.FindEntityType(typeof(Message))!
            .GetForeignKeys()
            .Single(f => f.Properties.Single().Name == "SenderUserId");
        Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
    }

    [Fact]
    public void PlayerProfileIsDeletedWithItsUser()
    {
        using var context = CreateContext();
        var fk = context.Model.FindEntityType(typeof(PlayerProfile))!
            .GetForeignKeys()
            .Single(f => f.Properties.Single().Name == "UserId");
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);
    }
}
