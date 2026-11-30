using System.Net;

namespace RouteWatch.Tests;

internal static class SampleData
{
    public const string Branch = "BR-004";

    // Pending 1, InTransit 2, Delivered 1, Exception 1.
    // S-2 deliberately contains a comma and quotation marks so CSV escaping is exercised.
    public const string FiveShipments = """
        {"branchCode":"BR-004","shipments":[
          {"trackingNumber":"S-1","branchCode":"BR-004","origin":"Cagayan de Oro","destination":"Valencia","status":"Pending","lastUpdatedUtc":"2026-11-10T08:30:00Z"},
          {"trackingNumber":"S-2","branchCode":"BR-004","origin":"Butuan, Agusan del Norte","destination":"Depot \"North\"","status":"InTransit","lastUpdatedUtc":"2026-11-10T09:15:00Z"},
          {"trackingNumber":"S-3","branchCode":"BR-004","origin":"Iligan","destination":"Malaybalay","status":"InTransit","lastUpdatedUtc":"2026-11-09T13:15:00Z"},
          {"trackingNumber":"S-4","branchCode":"BR-004","origin":"Valencia","destination":"Cagayan de Oro","status":"Delivered","lastUpdatedUtc":"2026-11-08T06:45:00Z"},
          {"trackingNumber":"S-5","branchCode":"BR-004","origin":"Manolo Fortich","destination":"Valencia","status":"Exception","lastUpdatedUtc":"2026-11-06T12:00:00Z"}
        ]}
        """;

    public static async Task SeedAsync(TestEnvironment env)
    {
        await env.Service.InitializeAsync();
        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = FiveShipments;
        await env.Service.RefreshAsync(TestData.BaseUrl, Branch);
    }
}
