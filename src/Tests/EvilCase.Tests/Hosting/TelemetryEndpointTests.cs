using Microsoft.Extensions.Configuration;

namespace EvilBrains.EvilCase.Tests.Hosting;

public class TelemetryEndpointTests
{
    private static IEnumerable<string> ShippedSettingsFiles => Directory.EnumerateFiles(AppContext.BaseDirectory, "appsettings*.json").Select(Path.GetFileName).OfType<string>().Order(StringComparer.Ordinal);

    [Test]
    public void TheHostSettingsFilesAreTheOnesUnderTest()
    {
        Assert.That(
            ShippedSettingsFiles,
            Is.SupersetOf(["appsettings.Development.json", "appsettings.json"]),
            "the host's settings files must reach the test output, or nothing here is being asserted");
    }

    [TestCaseSource(nameof(ShippedSettingsFiles))]
    public void NoSettingsFileSetsTheExporter(string fileName)
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, fileName))
            .Build();

        Assert.That(
            configuration.AsEnumerable().Select(static entry => entry.Key).Where(static key => key.StartsWith("OTEL_", StringComparison.OrdinalIgnoreCase)),
            Is.Empty,
            $"{fileName} must set no exporter, or a fresh clone ships its telemetry there unasked");
    }
}
