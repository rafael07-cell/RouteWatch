using RouteWatch.Core;
using Xunit;
using static RouteWatch.Tests.TestData;

namespace RouteWatch.Tests;

public sealed class Tc08PersistenceTests
{
    [Fact]
    public async Task SavedBranchRecords_AreStillAvailable_InANewSessionOnTheSameDatabaseFile()
    {
        await using var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001"); // session 1 saves to the file-backed database

        using var http = new HttpClient(new FakeHttpHandler());
        var session2 = new ShipmentService(http, env.Options); // a brand-new service instance
        await session2.InitializeAsync();                       // reopening must not wipe anything
        var reopened = await session2.GetBranchAsync("BR-001");

        Assert.Equal(2, reopened.Count);
        var first = reopened.Single(s => s.TrackingNumber == "TRACK-01");
        Assert.Equal(("BR-001", "Cagayan de Oro", "Valencia", "Pending"), (first.BranchCode, first.Origin, first.Destination, first.Status));
        Assert.Equal(new DateTimeOffset(2026, 11, 10, 8, 30, 0, TimeSpan.Zero), first.LastUpdatedUtc);
        var second = reopened.Single(s => s.TrackingNumber == "TRACK-02");
        Assert.Equal(("Depot, North", "Dock \"A\"", "InTransit"), (second.Origin, second.Destination, second.Status));
        Assert.Equal(new DateTimeOffset(2026, 11, 10, 9, 15, 0, TimeSpan.Zero), second.LastUpdatedUtc);
    }

    [Fact]
    public async Task ReopenedSession_CanUpdateStoredRecords_WithoutDuplicatingThem()
    {
        await using var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001");

        var handler = new FakeHttpHandler { Body = TestEnvironment.Fixture("branch-001-update.json") };
        using var http = new HttpClient(handler);
        var session2 = new ShipmentService(http, env.Options);
        await session2.InitializeAsync();
        await session2.RefreshAsync(BaseUrl, "BR-001");

        var stored = await StoredAsync(env);
        Assert.Equal(new[] { "TRACK-01", "TRACK-02", "TRACK-03" }, stored.Select(s => s.TrackingNumber).ToArray());
        Assert.Equal("Delivered", stored.Single(s => s.TrackingNumber == "TRACK-01").Status);
    }

    [Fact]
    public async Task InitializingAgain_DoesNotEraseStoredShipments()
    {
        await using var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001");

        await env.Service.InitializeAsync();
        await env.Service.InitializeAsync();

        Assert.Equal(2, (await StoredAsync(env)).Count);
    }
}
