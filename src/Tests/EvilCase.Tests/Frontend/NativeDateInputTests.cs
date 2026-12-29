using System.Text.RegularExpressions;

namespace EvilBrains.EvilCase.Tests.Frontend;

public partial class NativeDateInputTests
{
    [Test]
    public void NoScreenUsesTheBrowsersDateOrTimeInput()
    {
        var app = AppDirectory();
        var native = Directory
            .EnumerateFiles(app, "*.razor", SearchOption.AllDirectories)
            .Where(static path => NativeInput.IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(app, path))
            .ToList();

        Assert.That(native, Is.Empty, "a date and a time go through EcPicker, which shows them in the Czech form whatever the browser's language");
    }

    private static string AppDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var app = Path.Combine(directory.FullName, "App", "EvilCase.App");
            if (Directory.Exists(app))
                return app;
        }

        throw new DirectoryNotFoundException("The tests run inside the repository's src.");
    }

    [GeneratedRegex("""<InputDate\b|type="(?:date|time|datetime-local|month|week)"|InputDateType""", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex NativeInput { get; }
}
