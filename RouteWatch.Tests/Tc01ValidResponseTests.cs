using Xunit;
using static RouteWatch.Tests.TestData;

namespace RouteWatch.Tests;

public sealed class Tc01ValidResponseTests
{
    [Fact]
    public async Task ValidResponse_RequestsSelectedBranch_AndStoresEveryField()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        env.Handler.Body = TestEnvironment.Fixture("branch-001.json");

        var received = await env.Service.RefreshAsync(BaseUrl, "BR-001");

        Assert.Equal(2, received);
        Assert.Equal("/api/shipments", env.Handler.LastRequest!.AbsolutePath);
        Assert.Equal("?branchCode=BR-001", env.Handler.LastRequest.Query);

        var stored = await StoredAsync(env);
        Assert.Equal(2, stored.Count);

        var first = stored.Single(s => s.TrackingNumber == "TRACK-01");
        Assert.Equal("BR-001", first.BranchCode);
        Assert.Equal("Cagayan de Oro", first.Origin);
        Assert.Equal("Valencia", first.Destination);
        Assert.Equal("Pending", first.Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 10, 8, 30, 0, TimeSpan.Zero), first.LastUpdatedUtc);
        Assert.Equal(TimeSpan.Zero, first.LastUpdatedUtc.Offset);

        var second = stored.Single(s => s.TrackingNumber == "TRACK-02");
        Assert.Equal("BR-001", second.BranchCode);
        Assert.Equal("Depot, North", second.Origin);
        Assert.Equal("Dock \"A\"", second.Destination);
        Assert.Equal("InTransit", second.Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 10, 9, 15, 0, TimeSpan.Zero), second.LastUpdatedUtc);
    }

    [Fact]
    public async Task OtherValidBranchAndData_AreAlsoStoredCorrectly()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        env.Handler.Body = """
            {"branchCode":"BR-007","shipments":[{"trackingNumber":"ZX-9","branchCode":"BR-007","origin":"Iligan","destination":"Butuan","status":"Delivered","lastUpdatedUtc":"2026-12-01T01:02:03Z"}]}
            """;

        var received = await env.Service.RefreshAsync(BaseUrl, "BR-007");

        Assert.Equal(1, received);
        Assert.Equal("?branchCode=BR-007", env.Handler.LastRequest!.Query);
        var saved = Assert.Single(await StoredAsync(env));
        Assert.Equal(("BR-007", "ZX-9", "Iligan", "Butuan", "Delivered"),
            (saved.BranchCode, saved.TrackingNumber, saved.Origin, saved.Destination, saved.Status));
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 1, 2, 3, TimeSpan.Zero), saved.LastUpdatedUtc);
    }

    [Fact]
    public async Task ResponseForAnotherBranch_IsRejected_AndStoredDataIsUnchanged()
    {
        await using var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001");
        var before = await SnapshotAsync(env);

        env.Handler.Body = TestEnvironment.Fixture("branch-002.json"); // service answers with BR-002 data

        await Assert.ThrowsAsync<InvalidDataException>(() => env.Service.RefreshAsync(BaseUrl, "BR-001"));

        Assert.Equal(before, await SnapshotAsync(env));
        Assert.DoesNotContain(await StoredAsync(env), s => s.BranchCode == "BR-002");
    }
}
