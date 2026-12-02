using BukStatus.Core.Pot;
using BukStatus.Core.Teams;
using Microsoft.EntityFrameworkCore;

namespace BukStatus.Core.Groups;

public class BukStatusDbContext(DbContextOptions<BukStatusDbContext> options) : DbContext(options)
{
    public DbSet<BukStatus.Core.Administration.Administrator> Administrators => Set<BukStatus.Core.Administration.Administrator>();
    public DbSet<BukStatus.Core.Samvirk.SamvirkImport> SamvirkImports => Set<BukStatus.Core.Samvirk.SamvirkImport>();
    public DbSet<BukStatus.Core.Samvirk.SamvirkSettings> SamvirkSettings => Set<BukStatus.Core.Samvirk.SamvirkSettings>();
    public DbSet<BukStatus.Core.People.PersonFollowUp> PersonFollowUps => Set<BukStatus.Core.People.PersonFollowUp>();
    public DbSet<BukStatus.Core.Administration.AccessRequest> AccessRequests => Set<BukStatus.Core.Administration.AccessRequest>();
    public DbSet<BukStatus.Core.Administration.AccessNotificationSettings> AccessNotificationSettings => Set<BukStatus.Core.Administration.AccessNotificationSettings>();
    public DbSet<BukStatus.Core.Clubs.MyshareUserSession> MyshareUserSessions => Set<BukStatus.Core.Clubs.MyshareUserSession>();
    public DbSet<BukStatus.Core.Administration.LoginEvent> LoginEvents => Set<BukStatus.Core.Administration.LoginEvent>();
    public DbSet<OverviewPublication> OverviewPublications => Set<OverviewPublication>();
    public DbSet<OverviewViewer> OverviewViewers => Set<OverviewViewer>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
    public DbSet<Team> Teams => Set<Team>();
    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();
    public DbSet<MonthlyTarget> MonthlyTargets => Set<MonthlyTarget>();
    public DbSet<PotSettings> PotSettings => Set<PotSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BukStatus.Core.Administration.LoginEvent>().Property(l => l.DisplayName).HasMaxLength(200);
        modelBuilder.Entity<BukStatus.Core.Administration.LoginEvent>().HasIndex(l => l.PersonId);
        modelBuilder.Entity<OverviewPublication>().HasKey(p => p.ClubId);
        modelBuilder.Entity<OverviewPublication>().Property(p => p.ClubId).ValueGeneratedNever();
        modelBuilder.Entity<OverviewPublication>().HasMany(p => p.Viewers).WithOne().HasForeignKey(v => v.ClubId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<OverviewViewer>().HasKey(v => new { v.ClubId, v.PersonId });
        modelBuilder.Entity<BukStatus.Core.Administration.Administrator>().HasKey(a => a.PersonId);
        modelBuilder.Entity<BukStatus.Core.Administration.Administrator>().Property(a => a.PersonId).ValueGeneratedNever();
        modelBuilder.Entity<BukStatus.Core.Administration.Administrator>().Property(a => a.DisplayName).HasMaxLength(200);

        modelBuilder.Entity<BukStatus.Core.Samvirk.SamvirkSettings>().Property(s => s.Id).ValueGeneratedNever();
        modelBuilder.Entity<BukStatus.Core.Samvirk.SamvirkSettings>().Property(s => s.MinimumMonthlyAmount).HasPrecision(18, 2);
        modelBuilder.Entity<BukStatus.Core.Samvirk.SamvirkImport>().HasIndex(i => new { i.Hash, i.SnapshotDate }).IsUnique();

        modelBuilder.Entity<BukStatus.Core.People.PersonFollowUp>().HasKey(p => new { p.ClubId, p.PersonId });
        modelBuilder.Entity<BukStatus.Core.People.PersonFollowUp>().Property(p => p.Note).HasMaxLength(5000);

        modelBuilder.Entity<BukStatus.Core.Administration.AccessRequest>().HasKey(r => r.PersonId);
        modelBuilder.Entity<BukStatus.Core.Administration.AccessRequest>().Property(r => r.PersonId).ValueGeneratedNever();
        modelBuilder.Entity<BukStatus.Core.Administration.AccessRequest>().Property(r => r.DisplayName).HasMaxLength(200);
        modelBuilder.Entity<BukStatus.Core.Administration.AccessNotificationSettings>().Property(r => r.Id).ValueGeneratedNever();
        modelBuilder.Entity<BukStatus.Core.Administration.AccessNotificationSettings>().Property(r => r.Recipient).HasMaxLength(254);

        modelBuilder.Entity<BukStatus.Core.Clubs.MyshareUserSession>().HasKey(s => s.Id);

        modelBuilder.Entity<Team>(team =>
        {
            team.Property(t => t.Name).HasMaxLength(100);
            team.Property(t => t.LeaderName).HasMaxLength(200);
            team.Property(t => t.BonusPercent).HasPrecision(5, 4);
            team.HasIndex(t => t.Name).IsUnique();
            team.HasMany(t => t.Members).WithOne().HasForeignKey(m => m.TeamId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TeamMember>(member =>
        {
            member.Property(m => m.DisplayName).HasMaxLength(200);
            member.HasIndex(m => m.PersonId).IsUnique(); // one team per person
        });

        modelBuilder.Entity<MonthlyTarget>(target =>
        {
            target.Property(t => t.CumulativePercent).HasPrecision(5, 4);
            target.HasIndex(t => new { t.Year, t.Month }).IsUnique();
        });

        modelBuilder.Entity<PotSettings>(settings =>
        {
            settings.Property(s => s.Id).ValueGeneratedNever();
            settings.Property(s => s.Title).HasMaxLength(100);
            settings.Property(s => s.Subtitle).HasMaxLength(200);
            settings.Property(s => s.Milestones).HasMaxLength(100);
            settings.Property(s => s.SamvirkPercent).HasPrecision(5, 2);
            settings.Property(s => s.BukAjourPercentOverride).HasPrecision(5, 2);
            settings.Property(s => s.ExtraContributions).HasPrecision(18, 2);
            settings.Property(s => s.ExtraDescriptionFilter).HasMaxLength(200);
            settings.Property(s => s.ExtraExcludedPersonIds).HasMaxLength(2000);
            settings.Ignore(s => s.MilestoneList);
            settings.Ignore(s => s.ExcludedPersonIdList);
        });

        modelBuilder.Entity<Group>(group =>
        {
            group.Property(g => g.Name).HasMaxLength(100);
            group.HasIndex(g => g.Name).IsUnique();
            group.HasMany(g => g.Members).WithOne().HasForeignKey(m => m.GroupId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GroupMember>(member =>
        {
            member.Property(m => m.DisplayName).HasMaxLength(200);
            member.HasIndex(m => new { m.GroupId, m.PersonId }).IsUnique();
        });
    }
}
