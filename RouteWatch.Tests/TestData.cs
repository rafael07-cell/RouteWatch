using System.Net;
using Microsoft.EntityFrameworkCore;
using RouteWatch.Core;

namespace RouteWatch.Tests;

/// <summary>Shared helpers. They read the database directly so tests never depend on the code they are checking.</summary>
internal static class TestData
{
    public const string BaseUrl = "http://127.0.0.1:5080";

    public static async Task<List<Shipment>> StoredAsync(TestEnvironment env, string? branch = null)
    {
        await using var db = new ShipmentDb(env.Options);
        IQueryable<Shipment> query = db.Shipments.AsNoTracking();
        if (branch is not null) query = query.Where(s => s.BranchCode == branch);
        return await query.OrderBy(s => s.BranchCode).ThenBy(s => s.TrackingNumber).ToListAsync();
    }

    /// <summary>Every stored value as a comparable tuple, so "unchanged" can be asserted precisely.</summary>
    public static async Task<List<(string, string, string, string, string, DateTimeOffset)>> SnapshotAsync(TestEnvironment env)
    {
        var rows = await StoredAsync(env);
        return rows.Select(s => (s.BranchCode, s.TrackingNumber, s.Origin, s.Destination, s.Status, s.LastUpdatedUtc)).ToList();
    }

    /// <summary>Saves a fixture through a normal successful refresh (precondition for the failure tests).</summary>
    public static async Task SeedAsync(TestEnvironment env, string fixture, string branch)
    {
        await env.Service.InitializeAsync();
        env.Handler.Status = HttpStatusCode.OK;
        env.Handler.Body = TestEnvironment.Fixture(fixture);
        await env.Service.RefreshAsync(BaseUrl, branch);
    }
}
