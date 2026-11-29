using Xunit;
using static RouteWatch.Tests.TestData;

namespace RouteWatch.Tests;

public sealed class Tc03InvalidJsonTests
{
    [Fact]
    public async Task InvalidJsonWithSuccessStatus_ReportsFailure_AndKeepsSavedRecords()
    {
        await using var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001");
        var before = await SnapshotAsync(env);
        Assert.Equal(2, before.Count);

        env.Handler.Body = TestEnvironment.Fixture("invalid.json");

        await Assert.ThrowsAsync<InvalidDataException>(() => env.Service.RefreshAsync(BaseUrl, "BR-001"));

        var after = await SnapshotAsync(env);
        Assert.Equal(before, after);
    }
}
