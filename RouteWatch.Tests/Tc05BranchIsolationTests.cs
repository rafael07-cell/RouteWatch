using RouteWatch.Core;
using Xunit;
using static RouteWatch.Tests.TestData;

namespace RouteWatch.Tests;

public sealed class Tc05BranchIsolationTests
{
    private static async Task<TestEnvironment> TwoBranchesAsync()
    {
        var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001");
        await SeedAsync(env, "branch-002.json", "BR-002"); // both fixtures contain TRACK-01
        return env;
    }

    [Fact]
    public async Task Query_ReturnsOnlyTheSelectedBranch_WithItsOwnTrack01()
    {
        await using var env = await TwoBranchesAsync();

        var br1 = await env.Service.GetBranchAsync("BR-001");
        Assert.Equal(new[] { "TRACK-01", "TRACK-02" }, br1.Select(s => s.TrackingNumber).ToArray());
        Assert.All(br1, s => Assert.Equal("BR-001", s.BranchCode));
        var own1 = br1.Single(s => s.TrackingNumber == "TRACK-01");
        Assert.Equal(("Cagayan de Oro", "Valencia", "Pending"), (own1.Origin, own1.Destination, own1.Status));

        var br2 = await env.Service.GetBranchAsync("BR-002");
        var only = Assert.Single(br2);
        Assert.Equal("BR-002", only.BranchCode);
        Assert.Equal("TRACK-01", only.TrackingNumber);
        Assert.Equal(("Davao", "Tagum", "Delivered"), (only.Origin, only.Destination, only.Status));
    }

    [Fact]
    public async Task FiltersAndSummaries_UseOnlyTheSelectedBranch()
    {
        await using var env = await TwoBranchesAsync();
        var br1 = await env.Service.GetBranchAsync("BR-001");
        var br2 = await env.Service.GetBranchAsync("BR-002");

        // InTransit is left to TC-06; here only counts that do not depend on that separate defect.
        var s1 = ShipmentReports.Summarize(br1);
        Assert.Equal((2, 1, 0, 0), (s1.Total, s1.Pending, s1.Delivered, s1.Exception));
        var s2 = ShipmentReports.Summarize(br2);
        Assert.Equal((1, 0, 1, 0), (s2.Total, s2.Pending, s2.Delivered, s2.Exception));

        Assert.Equal(new[] { "TRACK-02" }, ShipmentReports.Filter(br1, "InTransit").Select(s => s.TrackingNumber).ToArray());
        Assert.Empty(ShipmentReports.Filter(br2, "InTransit"));
        var delivered2 = Assert.Single(ShipmentReports.Filter(br2, "Delivered"));
        Assert.Equal("BR-002", delivered2.BranchCode);
        Assert.Empty(ShipmentReports.Filter(br1, "Delivered"));
    }

    [Fact]
    public async Task RefreshingOneBranch_DoesNotTouchSameTrackingNumberInAnotherBranch()
    {
        await using var env = await TwoBranchesAsync();
        var br2Before = (await StoredAsync(env, "BR-002"))
            .Select(s => (s.TrackingNumber, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc)).ToList();

        env.Handler.Body = TestEnvironment.Fixture("branch-001-update.json"); // updates BR-001 TRACK-01
        await env.Service.RefreshAsync(BaseUrl, "BR-001");

        var br2After = (await StoredAsync(env, "BR-002"))
            .Select(s => (s.TrackingNumber, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc)).ToList();
        Assert.Equal(br2Before, br2After);
        Assert.Equal("Delivered", (await StoredAsync(env, "BR-001")).Single(s => s.TrackingNumber == "TRACK-01").Status);
    }
}
