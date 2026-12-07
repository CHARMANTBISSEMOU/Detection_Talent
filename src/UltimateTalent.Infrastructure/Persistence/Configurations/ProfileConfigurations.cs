using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UltimateTalent.Domain.Entities;

namespace UltimateTalent.Infrastructure.Persistence.Configurations;

public class PlayerProfileConfiguration : IEntityTypeConfiguration<PlayerProfile>
{
    public void Configure(EntityTypeBuilder<PlayerProfile> builder)
    {
        builder.ToTable("PlayerProfiles", t =>
        {
            t.HasCheckConstraint("CK_PlayerProfiles_HeightCm", "\"HeightCm\" IS NULL OR \"HeightCm\" BETWEEN 100 AND 250");
            t.HasCheckConstraint("CK_PlayerProfiles_WeightKg", "\"WeightKg\" IS NULL OR \"WeightKg\" BETWEEN 30 AND 200");
            t.HasCheckConstraint("CK_PlayerProfiles_ShirtNumber", "\"ShirtNumber\" IS NULL OR \"ShirtNumber\" BETWEEN 0 AND 99");
        });
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.ProfilePhotoPath).HasMaxLength(500);
        builder.Property(x => x.Nationality).HasMaxLength(100).IsRequired();
        builder.Property(x => x.CountryOfResidence).HasMaxLength(100).IsRequired();
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.PreferredFoot).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.PrimaryPosition).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.SecondaryPosition).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.CurrentClub).HasMaxLength(150).IsRequired();
        builder.Property(x => x.PreviousClub).HasMaxLength(150).IsRequired();
        builder.Property(x => x.AgeCategory).HasMaxLength(20).IsRequired();
        builder.Property(x => x.CompetitionLevel).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Bio).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.GuardianEmail).HasMaxLength(256);

        // Index de recherche (filtres combinables du scout)
        builder.HasIndex(x => new { x.IsPublic, x.PrimaryPosition });
        builder.HasIndex(x => x.Nationality);
        builder.HasIndex(x => new { x.CountryOfResidence, x.City });
        builder.HasIndex(x => x.CurrentClub);
        builder.HasIndex(x => x.DateOfBirth);

        builder.HasOne(x => x.User)
            .WithOne(u => u.PlayerProfile)
            .HasForeignKey<PlayerProfile>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class PlayerStatisticsConfiguration : IEntityTypeConfiguration<PlayerStatistics>
{
    public void Configure(EntityTypeBuilder<PlayerStatistics> builder)
    {
        builder.ToTable("PlayerStatistics", t =>
        {
            t.HasCheckConstraint("CK_PlayerStatistics_NonNegative",
                "\"MatchesPlayed\" >= 0 AND \"MinutesPlayed\" >= 0 AND \"Goals\" >= 0 AND \"Assists\" >= 0 " +
                "AND \"CleanSheets\" >= 0 AND \"Saves\" >= 0 AND \"YellowCards\" >= 0 AND \"RedCards\" >= 0");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Season).HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.PlayerProfileId, x.Season }).IsUnique();
        builder.HasOne(x => x.PlayerProfile)
            .WithMany(p => p.Statistics)
            .HasForeignKey(x => x.PlayerProfileId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class ScoutProfileConfiguration : IEntityTypeConfiguration<ScoutProfile>
{
    public void Configure(EntityTypeBuilder<ScoutProfile> builder)
    {
        builder.ToTable("ScoutProfiles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Organization).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Country).HasMaxLength(100).IsRequired();
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Bio).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Experience).HasMaxLength(4000).IsRequired();
        builder.HasOne(x => x.User).WithOne(u => u.ScoutProfile)
            .HasForeignKey<ScoutProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class CoachProfileConfiguration : IEntityTypeConfiguration<CoachProfile>
{
    public void Configure(EntityTypeBuilder<CoachProfile> builder)
    {
        builder.ToTable("CoachProfiles", t =>
            t.HasCheckConstraint("CK_CoachProfiles_ExperienceYears", "\"ExperienceYears\" IS NULL OR \"ExperienceYears\" BETWEEN 0 AND 70"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.CurrentClub).HasMaxLength(150).IsRequired();
        builder.Property(x => x.Country).HasMaxLength(100).IsRequired();
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Experience).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.Qualifications).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Bio).HasMaxLength(2000).IsRequired();
        builder.HasOne(x => x.User).WithOne(u => u.CoachProfile)
            .HasForeignKey<CoachProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class AgentProfileConfiguration : IEntityTypeConfiguration<AgentProfile>
{
    public void Configure(EntityTypeBuilder<AgentProfile> builder)
    {
        builder.ToTable("AgentProfiles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.LastName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Agency).HasMaxLength(150).IsRequired();
        builder.Property(x => x.LicenseNumber).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Country).HasMaxLength(100).IsRequired();
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Experience).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.Bio).HasMaxLength(2000).IsRequired();
        builder.HasOne(x => x.User).WithOne(u => u.AgentProfile)
            .HasForeignKey<AgentProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public class ClubProfileConfiguration : IEntityTypeConfiguration<ClubProfile>
{
    public void Configure(EntityTypeBuilder<ClubProfile> builder)
    {
        builder.ToTable("ClubProfiles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.LogoPath).HasMaxLength(500);
        builder.Property(x => x.Description).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.Country).HasMaxLength(100).IsRequired();
        builder.Property(x => x.City).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Website).HasMaxLength(300);
        builder.HasIndex(x => x.Name);
        builder.HasIndex(x => new { x.Country, x.City });
        builder.HasOne(x => x.User).WithOne(u => u.ClubProfile)
            .HasForeignKey<ClubProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
