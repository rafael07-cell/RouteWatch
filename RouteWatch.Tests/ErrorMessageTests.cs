using System.Net;
using RouteWatch.Core;
using RouteWatch.Desktop;
using Xunit;
using static RouteWatch.Tests.TestData;

namespace RouteWatch.Tests;

public sealed class ErrorMessageTests
{
    private sealed class UnreachableHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => throw new HttpRequestException("connection refused");
    }

    [Fact]
    public async Task Timeout_ShowsAFriendlyMessage_NotARawCancellationMessage()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        env.Client.Timeout = TimeSpan.FromMilliseconds(200);
        env.Handler.Delay = TimeSpan.FromSeconds(5);
        var vm = new MainViewModel(env.Service) { BaseAddress = BaseUrl, BranchCode = "BR-001" };

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Contains("did not respond in time", vm.Message);
        Assert.DoesNotContain("canceled", vm.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnreachableService_ShowsAFriendlyMessage()
    {
        await using var env = new TestEnvironment();
        await env.Service.InitializeAsync();
        using var http = new HttpClient(new UnreachableHandler());
        var service = new ShipmentService(http, env.Options);
        var vm = new MainViewModel(service) { BaseAddress = BaseUrl, BranchCode = "BR-001" };

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Contains("Could not reach the service", vm.Message);
    }

    [Fact]
    public async Task FailedRefresh_KeepsSavedRecordsVisible_AndIsNotReportedAsSuccess()
    {
        await using var env = new TestEnvironment();
        await SeedAsync(env, "branch-001.json", "BR-001");
        env.Handler.Status = HttpStatusCode.InternalServerError;
        var vm = new MainViewModel(env.Service) { BaseAddress = BaseUrl, BranchCode = "BR-001" };

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.StartsWith("Refresh failed", vm.Message);
        Assert.Contains("previously saved", vm.Message);
        Assert.Equal(2, vm.VisibleShipments.Count);
    }
}
