using System.Security.Claims;
using BukStatus.Core.Administration;
using BukStatus.Core.Clubs;
using BukStatus.Core.Groups;
using BukStatus.Core.Pot;
using BukStatus.Web.Auth;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BukStatus.Web.Tests;

public sealed class OverviewReaderTests : IDisposable
{
    readonly string path = Path.Combine(Path.GetTempPath(), $"buk-publication-{Guid.NewGuid():N}.db");
    readonly Factory factory;
    readonly Roster roster = new();
    readonly OverviewReader reader;
    public OverviewReaderTests()
    {
        factory = new(new DbContextOptionsBuilder<BukStatusDbContext>().UseSqlite($"Data Source={path};Pooling=False").Options);
        using var db = factory.CreateDbContext();
        db.Database.Migrate();
        var user = new ClaimsPrincipal(new ClaimsIdentity([new(BukClaims.PersonId, "21410")], "oidc"));
        var access = new AdministratorAccess(new HttpContextAccessor(), new State(user), new(factory), new(factory),
            Options.Create(new ClubAccessOptions()), Options.Create(new BukAuthOptions()), new(factory));
        reader = new(factory, access, roster);
    }
    public void Dispose() { if (File.Exists(path)) File.Delete(path); }
    static PotScreen Screen(string source = "lag", decimal simulation = 0) => new(new(source, "Club"), new(),
        new(500, 1, "source", true, null), simulation, new([], 0, 500, 0, PotStrategy.Even));

    [Fact]
    public async Task Publications_are_aggregate_only_and_membership_is_replaced_atomically()
    {
        await reader.PublishAsync(Screen());
        Assert.Single(await reader.ReadAsync(12345));
        Assert.Empty(await reader.ReadAsync(54321));
        using (var db = factory.CreateDbContext())
        {
            var saved = Assert.Single(db.OverviewPublications);
            Assert.DoesNotContain("Private Member Name", saved.SummaryJson);
            Assert.DoesNotContain("12345", saved.SummaryJson);
            Assert.Equal(500, Assert.Single(await reader.ReadAsync(12345)).Summary.Extra);
        }
        roster.MemberId = 54321;
        await reader.PublishAsync(Screen());
        Assert.Empty(await reader.ReadAsync(12345));
        Assert.Single(await reader.ReadAsync(54321));
    }
    [Theory]
    [InlineData("lag-1", 0)]
    [InlineData("lag", 100)]
    public async Task Team_views_and_simulations_never_replace_club_overview(string source, decimal simulation)
    {
        await reader.PublishAsync(Screen(source, simulation));
        Assert.Empty(await reader.ReadAsync(12345));
    }
    private sealed class Roster : IPotRoster
    {
        public int MemberId = 12345;
        public Task<ClubScope?> GetAsync(CancellationToken ct = default) => Task.FromResult<ClubScope?>(
            new(new(4050, 10016, "Club", [new(MemberId, "Private Member Name", null, null, null, null)]), 4050));
    }
    private sealed class Factory(DbContextOptions<BukStatusDbContext> options) : IDbContextFactory<BukStatusDbContext>
    { public BukStatusDbContext CreateDbContext() => new(options); }
    private sealed class State(ClaimsPrincipal user) : AuthenticationStateProvider
    { public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(new AuthenticationState(user)); }
}
