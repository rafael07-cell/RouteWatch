using Microsoft.EntityFrameworkCore;
using RouteWatch.Core;
using Xunit;
using static RouteWatch.Tests.TestData;

namespace RouteWatch.Tests;

public sealed class Tc04IdempotentSyncTests
{
    [Fact]
    public async Task RepeatedRefresh_DoesNotCreateDuplicates()
    {
        await using var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001");
        var afterFirst = await SnapshotAsync(env);

        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");
        var received = await env.Service.RefreshAsync(BaseUrl, "BR-001");

        Assert.Equal(2, received);
        var stored = await StoredAsync(env);
        Assert.Equal(2, stored.Count);
        Assert.Equal(2, stored.Select(s => (s.BranchCode, s.TrackingNumber)).Distinct().Count());
        Assert.Equal(afterFirst, await SnapshotAsync(env));
    }

    [Fact]
    public async Task Update_ReplacesExisting_InsertsNew_AndKeepsOmittedShipment()
    {
        await using var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001");

        env.Handler.Body = TestEnvironment.Fixture("branch-001-update.json");
        var received = await env.Service.RefreshAsync(BaseUrl, "BR-001");

        Assert.Equal(2, received);
        var stored = await StoredAsync(env, "BR-001");
        Assert.Equal(new[] { "TRACK-01", "TRACK-02", "TRACK-03" }, stored.Select(s => s.TrackingNumber).ToArray());

        var updated = stored.Single(s => s.TrackingNumber == "TRACK-01");
        Assert.Equal("Cagayan de Oro", updated.Origin);
        Assert.Equal("Valencia", updated.Destination);
        Assert.Equal("Delivered", updated.Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 12, 10, 0, 0, TimeSpan.Zero), updated.LastUpdatedUtc);

        var retained = stored.Single(s => s.TrackingNumber == "TRACK-02");
        Assert.Equal("Depot, North", retained.Origin);
        Assert.Equal("Dock \"A\"", retained.Destination);
        Assert.Equal("InTransit", retained.Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 10, 9, 15, 0, TimeSpan.Zero), retained.LastUpdatedUtc);

        var inserted = stored.Single(s => s.TrackingNumber == "TRACK-03");
        Assert.Equal("Iligan", inserted.Origin);
        Assert.Equal("Butuan", inserted.Destination);
        Assert.Equal("Exception", inserted.Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 12, 11, 0, 0, TimeSpan.Zero), inserted.LastUpdatedUtc);
    }

    [Fact]
    public async Task EmptyResponse_DeletesNothing()
    {
        await using var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001");
        env.Handler.Body = TestEnvironment.Fixture("branch-001-update.json");
        await env.Service.RefreshAsync(BaseUrl, "BR-001");
        var before = await SnapshotAsync(env);
        Assert.Equal(3, before.Count);

        env.Handler.Body = TestEnvironment.Fixture("empty-001.json");
        var received = await env.Service.RefreshAsync(BaseUrl, "BR-001");

        Assert.Equal(0, received);
        Assert.Equal(before, await SnapshotAsync(env));
    }

    [Fact]
    public async Task UpsertWorksForAnyBranchAndTrackingNumber()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();

        env.Handler.Body = """
            {"branchCode":"BR-009","shipments":[{"trackingNumber":"Q-1","branchCode":"BR-009","origin":"Davao","destination":"Tagum","status":"Pending","lastUpdatedUtc":"2026-12-01T00:00:00Z"}]}
            """;
        await env.Service.RefreshAsync(BaseUrl, "BR-009");

        env.Handler.Body = """
            {"branchCode":"BR-009","shipments":[{"trackingNumber":"Q-1","branchCode":"BR-009","origin":"Davao","destination":"Panabo","status":"Delivered","lastUpdatedUtc":"2026-12-02T05:06:07Z"}]}
            """;
        await env.Service.RefreshAsync(BaseUrl, "BR-009");

        var only = Assert.Single(await StoredAsync(env));
        Assert.Equal(("BR-009", "Q-1", "Davao", "Panabo", "Delivered"),
            (only.BranchCode, only.TrackingNumber, only.Origin, only.Destination, only.Status));
        Assert.Equal(new DateTimeOffset(2026, 12, 2, 5, 6, 7, TimeSpan.Zero), only.LastUpdatedUtc);
    }

    [Fact]
    public async Task Database_RejectsDuplicateBranchAndTrackingNumber()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        await using var db = new ShipmentDb(env.Options);
        Shipment Make() => new()
        {
            BranchCode = "BR-001", TrackingNumber = "DUP-1", Origin = "A", Destination = "B",
            Status = "Pending", LastUpdatedUtc = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero)
        };
        db.Shipments.Add(Make());
        db.Shipments.Add(Make());

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
