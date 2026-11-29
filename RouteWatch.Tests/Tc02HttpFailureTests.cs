using System.Net;
using Xunit;
using static RouteWatch.Tests.TestData;

namespace RouteWatch.Tests;

public sealed class Tc02HttpFailureTests
{
    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task UnsuccessfulResponse_ReportsFailure_AndKeepsSavedRecords(HttpStatusCode status)
    {
        await using var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001");
        var before = await SnapshotAsync(env);
        Assert.Equal(2, before.Count);

        // Unsuccessful status, but the body is a perfectly valid EMPTY payload for the same branch.
        env.Handler.Status = status;
        env.Handler.Body = TestEnvironment.Fixture("empty-001.json");

        await Assert.ThrowsAsync<HttpRequestException>(() => env.Service.RefreshAsync(BaseUrl, "BR-001"));

        var after = await SnapshotAsync(env);
        Assert.Equal(before, after);
    }
}
