using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UltimateTalent.Domain.Entities;

namespace UltimateTalent.Infrastructure.Persistence.Configurations;

public class MediaConfiguration : IEntityTypeConfiguration<Media>
{
    public void Configure(EntityTypeBuilder<Media> builder)
    {
        builder.ToTable("Media", t =>
            t.HasCheckConstraint("CK_Media_SizeBytes", "\"SizeBytes\" > 0"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Context).HasMaxLength(200).IsRequired();
        builder.Property(x => x.OriginalFileName).HasMaxLength(260).IsRequired();
        builder.Property(x => x.StoragePath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Sha256).HasMaxLength(64).IsRequired();

        builder.HasIndex(x => new { x.PlayerProfileId, x.CreatedAtUtc });
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.StoragePath).IsUnique();

        builder.HasOne(x => x.PlayerProfile)
            .WithMany(p => p.MediaItems)
            .HasForeignKey(x => x.PlayerProfileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
{
    public void Configure(EntityTypeBuilder<Favorite> builder)
    {
        builder.ToTable("Favorites");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.OwnerUserId, x.PlayerProfileId }).IsUnique();
        builder.HasIndex(x => x.PlayerProfileId);
        builder.HasOne(x => x.OwnerUser).WithMany().HasForeignKey(x => x.OwnerUserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.PlayerProfile).WithMany().HasForeignKey(x => x.PlayerProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProspectListConfiguration : IEntityTypeConfiguration<ProspectList>
{
    public void Configure(EntityTypeBuilder<ProspectList> builder)
    {
        builder.ToTable("ProspectLists");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.HasIndex(x => new { x.OwnerUserId, x.Name }).IsUnique();
        builder.HasOne(x => x.OwnerUser).WithMany().HasForeignKey(x => x.OwnerUserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProspectListItemConfiguration : IEntityTypeConfiguration<ProspectListItem>
{
    public void Configure(EntityTypeBuilder<ProspectListItem> builder)
    {
        builder.ToTable("ProspectListItems");
        builder.HasKey(x => new { x.ProspectListId, x.PlayerProfileId });
        builder.HasIndex(x => x.PlayerProfileId);
        builder.HasOne(x => x.ProspectList).WithMany(l => l.Items).HasForeignKey(x => x.ProspectListId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.PlayerProfile).WithMany().HasForeignKey(x => x.PlayerProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ScoutingNoteConfiguration : IEntityTypeConfiguration<ScoutingNote>
{
    public void Configure(EntityTypeBuilder<ScoutingNote> builder)
    {
        builder.ToTable("ScoutingNotes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Content).HasMaxLength(4000).IsRequired();
        builder.HasIndex(x => new { x.AuthorUserId, x.PlayerProfileId });
        builder.HasOne(x => x.AuthorUser).WithMany().HasForeignKey(x => x.AuthorUserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.PlayerProfile).WithMany().HasForeignKey(x => x.PlayerProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class OpportunityConfiguration : IEntityTypeConfiguration<Opportunity>
{
    public void Configure(EntityTypeBuilder<Opportunity> builder)
    {
        builder.ToTable("Opportunities", t =>
        {
            t.HasCheckConstraint("CK_Opportunities_AgeRange",
                "\"MinAge\" IS NULL OR \"MaxAge\" IS NULL OR \"MinAge\" <= \"MaxAge\"");
            t.HasCheckConstraint("CK_Opportunities_AgeBounds",
                "(\"MinAge\" IS NULL OR \"MinAge\" >= 0) AND (\"MaxAge\" IS NULL OR \"MaxAge\" <= 60)");
            t.HasCheckConstraint("CK_Opportunities_Deadline",
                "\"DeadlineUtc\" IS NULL OR \"DeadlineUtc\" >= \"PublishedAtUtc\"");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Position).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(6000).IsRequired();
        builder.Property(x => x.OrganizationName).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Country).HasMaxLength(100).IsRequired();
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.SelectionCriteria).HasMaxLength(4000).IsRequired();

        builder.HasIndex(x => new { x.Status, x.DeadlineUtc });
        builder.HasIndex(x => x.Type);
        builder.HasIndex(x => new { x.Country, x.City });
        builder.HasIndex(x => x.Position);
        builder.HasIndex(x => x.PublisherUserId);

        // Une offre n'est pas supprimée avec son éditeur : on la clôture ou on anonymise le compte.
        builder.HasOne(x => x.Publisher).WithMany().HasForeignKey(x => x.PublisherUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ClubProfile).WithMany().HasForeignKey(x => x.ClubProfileId).OnDelete(DeleteBehavior.SetNull);
    }
}

public class OpportunityApplicationConfiguration : IEntityTypeConfiguration<OpportunityApplication>
{
    public void Configure(EntityTypeBuilder<OpportunityApplication> builder)
    {
        builder.ToTable("Applications");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.CoverMessage).HasMaxLength(2000).IsRequired();
        builder.HasIndex(x => new { x.OpportunityId, x.PlayerProfileId }).IsUnique();
        builder.HasIndex(x => new { x.OpportunityId, x.Status });
        builder.HasIndex(x => x.PlayerProfileId);
        builder.HasOne(x => x.Opportunity).WithMany(o => o.Applications).HasForeignKey(x => x.OpportunityId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.PlayerProfile).WithMany().HasForeignKey(x => x.PlayerProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ProposalConfiguration : IEntityTypeConfiguration<Proposal>
{
    public void Configure(EntityTypeBuilder<Proposal> builder)
    {
        builder.ToTable("Proposals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Message).HasMaxLength(4000).IsRequired();
        builder.HasIndex(x => new { x.PlayerProfileId, x.Status });
        builder.HasIndex(x => x.SenderUserId);
        builder.HasOne(x => x.SenderUser).WithMany().HasForeignKey(x => x.SenderUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.PlayerProfile).WithMany().HasForeignKey(x => x.PlayerProfileId).OnDelete(DeleteBehavior.Cascade);
    }
}
