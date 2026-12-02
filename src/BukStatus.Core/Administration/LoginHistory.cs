using BukStatus.Core.Groups;
using Microsoft.EntityFrameworkCore;

namespace BukStatus.Core.Administration;

public sealed class LoginEvent
{
    public long Id { get; set; }
    public int PersonId { get; set; }
    public string DisplayName { get; set; } = "";
    public DateTime LoggedInAtUtc { get; set; }
}

public sealed class LoginHistory(IDbContextFactory<BukStatusDbContext> factory)
{
    public async Task RecordAsync(int personId, string? name, CancellationToken ct = default)
    {
        if (personId <= 0) return;
        await using var db = await factory.CreateDbContextAsync(ct);
        var displayName = string.IsNullOrWhiteSpace(name) ? $"Person {personId}" : name.Trim();
        db.LoginEvents.Add(new() { PersonId = personId, DisplayName = displayName[..Math.Min(200, displayName.Length)], LoggedInAtUtc = DateTime.UtcNow });
        await db.SaveChangesAsync(ct);
    }
    public async Task<(List<LoginEvent> Events, int Total)> GetAsync(int actor, string? search, int page, CancellationToken ct = default)
    {
        RequireSuper(actor);
        await using var db = await factory.CreateDbContextAsync(ct);
        var query = db.LoginEvents.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            var id = int.TryParse(search, out var value) ? value : 0;
            var term = search.ToLower();
            query = query.Where(l => l.DisplayName.ToLower().Contains(term) || l.PersonId == id);
        }
        return (await query.OrderByDescending(l => l.Id).Skip(Math.Max(0, page) * 50).Take(50).ToListAsync(ct), await query.CountAsync(ct));
    }
    public async Task<LoginEvent> FindAsync(int actor, long id, CancellationToken ct = default)
    {
        RequireSuper(actor);
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.LoginEvents.AsNoTracking().SingleOrDefaultAsync(l => l.Id == id, ct) ?? throw new GroupException("Innloggingen finnes ikke.");
    }
    private static void RequireSuper(int actor)
    {
        if (actor != AdministratorStore.SuperAdminPersonId) throw new UnauthorizedAccessException();
    }
}
