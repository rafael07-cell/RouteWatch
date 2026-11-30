using System.Globalization;
using RouteWatch.Core;
using RouteWatch.Desktop;
using Xunit;

namespace RouteWatch.Tests;

public sealed class Tc07CsvExportTests
{
    private static readonly string[] Header = { "TrackingNumber", "Origin", "Destination", "Status", "LastUpdatedUtc" };

    private static Shipment Make(string id, string origin, string destination, string status, DateTimeOffset when) => new()
    {
        BranchCode = "BR-001", TrackingNumber = id, Origin = origin, Destination = destination, Status = status, LastUpdatedUtc = when
    };

    private static string TempCsv() => Path.Combine(Path.GetTempPath(), $"routewatch-{Guid.NewGuid():N}.csv");

    [Fact]
    public void Csv_HasTheRequiredHeaderAndOneRowPerShipment_InOrder()
    {
        var shipments = new[]
        {
            Make("A-1", "Cagayan de Oro", "Valencia", "Pending", new DateTimeOffset(2026, 11, 10, 8, 30, 0, TimeSpan.Zero)),
            Make("A-2", "Iligan", "Butuan", "Delivered", new DateTimeOffset(2026, 11, 12, 10, 0, 0, TimeSpan.Zero).AddTicks(1234567)),
        };

        var rows = CsvParser.Parse(ShipmentReports.Csv(shipments));

        Assert.Equal(3, rows.Count);
        Assert.Equal(Header, rows[0].ToArray());
        Assert.Equal(new[] { "A-1", "Cagayan de Oro", "Valencia", "Pending", "2026-11-10T08:30:00Z" }, rows[1].ToArray());
        Assert.Equal(new[] { "A-2", "Iligan", "Butuan", "Delivered", "2026-11-12T10:00:00.1234567Z" }, rows[2].ToArray());
        Assert.Equal(shipments[1].LastUpdatedUtc,
            DateTimeOffset.Parse(rows[2][4], CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal));
    }

    [Fact]
    public void Csv_EscapesCommasQuotesAndLineBreaks_SoTheyParseBackExactly()
    {
        var when = new DateTimeOffset(2026, 11, 10, 8, 30, 0, TimeSpan.Zero);
        var tricky = new[]
        {
            Make("B-1", "Depot, North", "Dock \"A\"", "InTransit", when),
            Make("B-2", "Line one\nLine two", "Plain", "Pending", when),
            Make("B-3", "Windows\r\nBreak", "Both, \"mixed\"\nvalues", "Exception", when),
        };

        var rows = CsvParser.Parse(ShipmentReports.Csv(tricky));

        Assert.Equal(4, rows.Count);
        Assert.All(rows, r => Assert.Equal(5, r.Count));
        for (var i = 0; i < tricky.Length; i++)
        {
            var r = rows[i + 1];
            Assert.Equal(tricky[i].TrackingNumber, r[0]);
            Assert.Equal(tricky[i].Origin, r[1]);
            Assert.Equal(tricky[i].Destination, r[2]);
            Assert.Equal(tricky[i].Status, r[3]);
            Assert.Equal("2026-11-10T08:30:00Z", r[4]);
        }
    }

    [Fact]
    public async Task ExportCommand_WritesExactlyTheDisplayedRows_ForTheActiveFilter()
    {
        await using var env = new TestEnvironment();
        await SampleData.SeedAsync(env);
        var vm = new MainViewModel(env.Service) { BranchCode = SampleData.Branch };
        await vm.LoadCommand.ExecuteAsync(null);
        vm.SelectedStatus = "InTransit";
        var path = TempCsv();
        try
        {
            vm.ChooseExportFileAsync = _ => Task.FromResult<string?>(path);
            await vm.ExportCommand.ExecuteAsync(null);

            Assert.StartsWith("Exported 2 displayed", vm.Message);
            var rows = CsvParser.Parse(await File.ReadAllTextAsync(path));
            Assert.Equal(3, rows.Count);
            Assert.Equal(Header, rows[0].ToArray());
            Assert.Equal(new[] { "S-2", "Butuan, Agusan del Norte", "Depot \"North\"", "InTransit", "2026-11-10T09:15:00Z" }, rows[1].ToArray());
            Assert.Equal(new[] { "S-3", "Iligan", "Malaybalay", "InTransit", "2026-11-09T13:15:00Z" }, rows[2].ToArray());
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task ExportCommand_WithAllFilter_WritesEveryShipment()
    {
        await using var env = new TestEnvironment();
        await SampleData.SeedAsync(env);
        var vm = new MainViewModel(env.Service) { BranchCode = SampleData.Branch };
        await vm.LoadCommand.ExecuteAsync(null);
        var path = TempCsv();
        try
        {
            vm.ChooseExportFileAsync = _ => Task.FromResult<string?>(path);
            await vm.ExportCommand.ExecuteAsync(null);

            var rows = CsvParser.Parse(await File.ReadAllTextAsync(path));
            Assert.Equal(6, rows.Count);
            Assert.All(rows, r => Assert.Equal(5, r.Count));
            Assert.Equal(new[] { "S-1", "S-2", "S-3", "S-4", "S-5" }, rows.Skip(1).Select(r => r[0]).ToArray());
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public async Task ExportCommand_WithNothingDisplayed_ReportsItAndWritesNoFile()
    {
        await using var env = new TestEnvironment();
        var vm = new MainViewModel(env.Service) { BranchCode = "BR-001" };
        await vm.LoadCommand.ExecuteAsync(null); // empty database
        var path = TempCsv();
        vm.ChooseExportFileAsync = _ => Task.FromResult<string?>(path);

        await vm.ExportCommand.ExecuteAsync(null);

        Assert.Equal("There are no displayed shipments to export.", vm.Message);
        Assert.False(File.Exists(path));
    }
}
