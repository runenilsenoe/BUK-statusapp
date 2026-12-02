using System.Text.Json;
using BukStatus.Core.Groups;
using BukStatus.Core.Pot;
using Microsoft.EntityFrameworkCore;

namespace BukStatus.Web.Auth;

public sealed record PublishedOverview(int ClubId, string ClubName, DateTime UpdatedAtUtc, OverviewSummary Summary);

public sealed class OverviewReader(IDbContextFactory<BukStatusDbContext> factory, AdministratorAccess access,
    IPotRoster roster)
{
    public async Task PublishAsync(PotScreen screen, CancellationToken ct = default)
    {
        await access.RequireAsync(ct);
        if (screen.Source.Key != PotSource.AllTeamsKey || screen.Simulated != 0) return;
        var scope = await roster.GetAsync(ct);
        // No membership guessed from teams, simulated data or request parameters.
        if (scope is null) return;
        var summary = new OverviewSummary(screen.Result.OnTrackWithPotPercent, screen.SamvirkPercent, screen.CombinedPercent,
            screen.Collection?.Total, screen.Collection?.Revenue, screen.Collection?.Operations,
            screen.Extra.Amount, screen.Settings.MilestoneList.ToArray());
        await using var db = await factory.CreateDbContextAsync(ct);
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var row = await db.OverviewPublications.Include(p => p.Viewers).SingleOrDefaultAsync(p => p.ClubId == scope.Club.Id, ct);
        if (row is null) { row = new() { ClubId = scope.Club.Id }; db.OverviewPublications.Add(row); }
        row.ClubName = scope.Club.Name;
        row.UpdatedAtUtc = DateTime.UtcNow;
        row.SummaryJson = JsonSerializer.Serialize(summary);
        var members = scope.Club.Members.Select(m => m.Id).ToHashSet();
        db.OverviewViewers.RemoveRange(row.Viewers.Where(v => !members.Contains(v.PersonId)));
        var existing = row.Viewers.Select(v => v.PersonId).ToHashSet();
        row.Viewers.AddRange(members.Except(existing).Select(id => new OverviewViewer { ClubId = row.ClubId, PersonId = id }));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task<List<PublishedOverview>> ReadAsync(int personId, CancellationToken ct = default)
    {
        if (personId <= 0) throw new UnauthorizedAccessException();
        await using var db = await factory.CreateDbContextAsync(ct);
        // A BCC login alone does not reveal another club's aggregates. Membership comes from the last full MyShare roster.
        var rows = await db.OverviewPublications.AsNoTracking().Where(p => p.Viewers.Any(v => v.PersonId == personId))
            .OrderBy(p => p.ClubName).ToListAsync(ct);
        return rows.Select(p => new PublishedOverview(p.ClubId, p.ClubName, p.UpdatedAtUtc,
            JsonSerializer.Deserialize<OverviewSummary>(p.SummaryJson)!)).ToList();
    }
}
