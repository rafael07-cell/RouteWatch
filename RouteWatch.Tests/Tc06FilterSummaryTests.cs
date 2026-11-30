using RouteWatch.Core;
using RouteWatch.Desktop;
using Xunit;
using static RouteWatch.Tests.TestData;

namespace RouteWatch.Tests;

public sealed class Tc06FilterSummaryTests
{
    private static async Task<MainViewModel> LoadedAsync(TestEnvironment env, string branch)
    {
        var vm = new MainViewModel(env.Service) { BranchCode = branch };
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.Equal($"Branch {branch}", vm.LoadedBranchLabel); // proves the stored records really loaded
        return vm;
    }

    private static string[] Ids(MainViewModel vm) => vm.VisibleShipments.Select(s => s.TrackingNumber).ToArray();

    private static void AssertSummary(MainViewModel vm, int total, int pending, int inTransit, int delivered, int exception) =>
        Assert.Equal((total, pending, inTransit, delivered, exception),
            (vm.TotalCount, vm.PendingCount, vm.InTransitCount, vm.DeliveredCount, vm.ExceptionCount));

    [Fact]
    public async Task InTransitFilter_ShowsOnlyMatch_SummaryStaysComplete_AndAllRestoresTheList()
    {
        await using var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001");
        var vm = await LoadedAsync(env, "BR-001");

        Assert.Equal(new[] { "TRACK-01", "TRACK-02" }, Ids(vm));
        AssertSummary(vm, total: 2, pending: 1, inTransit: 1, delivered: 0, exception: 0);

        vm.SelectedStatus = "InTransit";
        Assert.Equal(new[] { "TRACK-02" }, Ids(vm));
        Assert.Equal(1, vm.VisibleCount);
        AssertSummary(vm, 2, 1, 1, 0, 0); // the summary still covers the whole branch

        vm.SelectedStatus = "All";
        Assert.Equal(new[] { "TRACK-01", "TRACK-02" }, Ids(vm));
        Assert.Equal(2, vm.VisibleCount);
        AssertSummary(vm, 2, 1, 1, 0, 0);
    }

    [Theory]
    [InlineData("All", "S-1,S-2,S-3,S-4,S-5")]
    [InlineData("Pending", "S-1")]
    [InlineData("InTransit", "S-2,S-3")]
    [InlineData("Delivered", "S-4")]
    [InlineData("Exception", "S-5")]
    public async Task EachFilter_ShowsOnlyThatStatus_AndTheSummaryNeverChanges(string status, string expectedIds)
    {
        await using var env = new TestEnvironment();
        await SampleData.SeedAsync(env);
        var vm = await LoadedAsync(env, SampleData.Branch);

        vm.SelectedStatus = status;

        Assert.Equal(expectedIds.Split(','), Ids(vm));
        Assert.Equal(expectedIds.Split(',').Length, vm.VisibleCount);
        AssertSummary(vm, total: 5, pending: 1, inTransit: 2, delivered: 1, exception: 1);
    }

    [Fact]
    public async Task Summarize_CountsEachStatus_OfTheStoredBranch()
    {
        await using var env = new TestEnvironment();
        await SampleData.SeedAsync(env);

        var stored = await env.Service.GetBranchAsync(SampleData.Branch);
        var s = ShipmentReports.Summarize(stored);

        Assert.Equal((5, 1, 2, 1, 1), (s.Total, s.Pending, s.InTransit, s.Delivered, s.Exception));
        Assert.Equal(new[] { "S-2", "S-3" }, ShipmentReports.Filter(stored, "InTransit").Select(x => x.TrackingNumber).ToArray());
    }
}
