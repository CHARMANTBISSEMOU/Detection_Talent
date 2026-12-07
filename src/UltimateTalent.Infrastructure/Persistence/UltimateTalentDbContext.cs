using Microsoft.EntityFrameworkCore;
using UltimateTalent.Domain.Common;
using UltimateTalent.Domain.Entities;

namespace UltimateTalent.Infrastructure.Persistence;

public class UltimateTalentDbContext : DbContext
{
    public UltimateTalentDbContext(DbContextOptions<UltimateTalentDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Equipe> Equipes => Set<Equipe>(); // Donne accès aux équipes sportives.
    public DbSet<MatchFootball> Matchs => Set<MatchFootball>(); // Donne accès aux rencontres.
    public DbSet<ParticipationMatch> Participations => Set<ParticipationMatch>(); // Donne accès aux performances individuelles.
    public DbSet<ClipVideo> ClipsVideo => Set<ClipVideo>(); // Donne accès aux extraits vidéo rattachés aux joueurs.
    public DbSet<AnnotationVideo> AnnotationsVideo => Set<AnnotationVideo>(); // Donne accès aux annotations minutées et brouillons IA.
    public DbSet<User> Users => Set<User>();
    public DbSet<PlayerProfile> PlayerProfiles => Set<PlayerProfile>();
    public DbSet<ScoutProfile> ScoutProfiles => Set<ScoutProfile>();
    public DbSet<CoachProfile> CoachProfiles => Set<CoachProfile>();
    public DbSet<AgentProfile> AgentProfiles => Set<AgentProfile>();
    public DbSet<ClubProfile> ClubProfiles => Set<ClubProfile>();
    public DbSet<PlayerStatistics> PlayerStatistics => Set<PlayerStatistics>();
    public DbSet<Media> MediaItems => Set<Media>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<ProspectList> ProspectLists => Set<ProspectList>();
    public DbSet<ProspectListItem> ProspectListItems => Set<ProspectListItem>();
    public DbSet<ScoutingNote> ScoutingNotes => Set<ScoutingNote>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();
    public DbSet<OpportunityApplication> Applications => Set<OpportunityApplication>();
    public DbSet<Proposal> Proposals => Set<Proposal>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationParticipant> ConversationParticipants => Set<ConversationParticipant>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<EmailVerification> EmailVerifications => Set<EmailVerification>();
    public DbSet<PasswordResetToken> PasswordResetTokens => Set<PasswordResetToken>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(UltimateTalentDbContext).Assembly);
        modelBuilder.Entity<Equipe>().HasOne<ClubProfile>().WithMany().HasForeignKey(equipe => equipe.ClubId).OnDelete(DeleteBehavior.Restrict); // Protège l'historique de l'équipe.
        modelBuilder.Entity<MatchFootball>().HasOne<Equipe>().WithMany().HasForeignKey(match => match.EquipeDomicileId).OnDelete(DeleteBehavior.Restrict); // Exige une équipe domicile enregistrée.
        modelBuilder.Entity<MatchFootball>().HasOne<Equipe>().WithMany().HasForeignKey(match => match.EquipeExterieureId).OnDelete(DeleteBehavior.Restrict); // Exige une équipe extérieure enregistrée.
        modelBuilder.Entity<MatchFootball>().ToTable("Matchs", table => table.HasCheckConstraint("CK_Matchs_EquipesDistinctes", "\"EquipeDomicileId\" <> \"EquipeExterieureId\"")); // Interdit à une équipe de jouer contre elle-même.
        modelBuilder.Entity<ParticipationMatch>().HasOne<MatchFootball>().WithMany().HasForeignKey(participation => participation.MatchId).OnDelete(DeleteBehavior.Cascade); // Lie chaque participation à son match.
        modelBuilder.Entity<ParticipationMatch>().HasOne<PlayerProfile>().WithMany().HasForeignKey(participation => participation.JoueurId).OnDelete(DeleteBehavior.Restrict); // Exige un profil joueur existant.
        modelBuilder.Entity<ParticipationMatch>().HasOne<Equipe>().WithMany().HasForeignKey(participation => participation.EquipeId).OnDelete(DeleteBehavior.Restrict); // Conserve l'équipe jouée pour l'historique.
        modelBuilder.Entity<ParticipationMatch>().HasIndex(participation => new { participation.MatchId, participation.JoueurId }).IsUnique(); // Évite le double comptage d'un joueur pour un match.
        modelBuilder.Entity<ParticipationMatch>().Property(participation => participation.PosteJoue).HasConversion<string>(); // Rend le poste lisible dans PostgreSQL.
        modelBuilder.Entity<ClipVideo>().HasOne<PlayerProfile>().WithMany().HasForeignKey(clip => clip.JoueurId).OnDelete(DeleteBehavior.Cascade); // Supprime les clips si le profil joueur disparaît.
        modelBuilder.Entity<ClipVideo>().HasOne<MatchFootball>().WithMany().HasForeignKey(clip => clip.MatchId).OnDelete(DeleteBehavior.SetNull); // Conserve le clip même si une rencontre est détachée.
        modelBuilder.Entity<ClipVideo>().HasOne<Media>().WithMany().HasForeignKey(clip => clip.MediaId).OnDelete(DeleteBehavior.SetNull); // Relie facultativement l'extrait à la table générale des médias.
        modelBuilder.Entity<AnnotationVideo>().HasOne<ClipVideo>().WithMany().HasForeignKey(annotation => annotation.ClipId).OnDelete(DeleteBehavior.Cascade); // Lie chaque annotation horodatée à son extrait vidéo.
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampUpdatedAt();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampUpdatedAt();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void StampUpdatedAt()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<IHasUpdatedAt>()
                     .Where(e => e.State == EntityState.Modified))
        {
            entry.Entity.UpdatedAtUtc = now;
        }
    }
}
