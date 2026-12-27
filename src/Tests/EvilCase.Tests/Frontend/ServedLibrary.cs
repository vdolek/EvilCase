using System.Diagnostics;
using System.Text.RegularExpressions;
using EvilBrains.EvilCase.Tests.Hosting;

namespace EvilBrains.EvilCase.Tests.Frontend;

/// <summary>
/// Libraries the app serves, run in Node.js, a build prerequisite of the app.
/// </summary>
internal sealed partial class ServedLibrary : IDisposable
{
    private readonly string[] paths;

    private readonly EvilCaseHost host = new();

    private readonly HttpClient client;

    private readonly string directory = Directory.CreateTempSubdirectory("evilcase-library-").FullName;

    public ServedLibrary(params string[] paths)
    {
        this.paths = paths;
        this.client = this.host.CreateClient();
    }

    /// <summary>
    /// Runs the module script with the libraries' file URLs as <c>process.argv[1]</c> onwards and the arguments after
    /// them, and returns what it printed.
    /// </summary>
    public async Task<string> Run(string script, params string[] arguments)
    {
        foreach (var path in this.paths)
            await this.Fetch(path);

        var libraries = this.paths.Select(this.FileOf).ToList();

        var start = new ProcessStartInfo("node") { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };

        // The served modules are ES modules under their own .js names.
        await File.WriteAllTextAsync(Path.Combine(this.directory, "package.json"), """{ "type": "module" }""");

        start.ArgumentList.Add("--input-type=module");
        start.ArgumentList.Add("--eval");
        start.ArgumentList.Add(script);

        foreach (var library in libraries)
            start.ArgumentList.Add(new Uri(library).AbsoluteUri);

        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        using var node = Process.Start(start)!;

        var output = node.StandardOutput.ReadToEndAsync();
        var error = node.StandardError.ReadToEndAsync();

        await node.WaitForExitAsync();

        Assert.That(node.ExitCode, Is.Zero, await error);

        return await output;
    }

    // Under its served path, so that a module finds the modules it imports, which are fetched with it.
    private async Task Fetch(string path)
    {
        var file = this.FileOf(path);

        if (File.Exists(file))
            return;

        var content = await this.client.GetStringAsync(new Uri(path, UriKind.Relative));

        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        await File.WriteAllTextAsync(file, content);

        foreach (Match import in RelativeImport.Matches(content))
            await this.Fetch(new Uri(new Uri(new Uri("http://served"), path), import.Groups["module"].Value).AbsolutePath);
    }

    private string FileOf(string path)
    {
        return Path.Combine(this.directory, path.TrimStart('/'));
    }

    [GeneratedRegex("""from\s*["'](?<module>\.{1,2}/[^"']+)["']""", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex RelativeImport { get; }

    public void Dispose()
    {
        this.client.Dispose();
        this.host.Dispose();
        Directory.Delete(this.directory, recursive: true);
    }
}
