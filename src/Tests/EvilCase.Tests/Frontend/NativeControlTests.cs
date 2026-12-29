using System.Text.RegularExpressions;

namespace EvilBrains.EvilCase.Tests.Frontend;

public partial class NativeControlTests
{
    [Test]
    public void NoScreenUsesTheBrowsersDateOrTimeInput()
    {
        Assert.That(
            ComponentsWith(NativeInput), Is.Empty, "a date and a time go through EcPicker, which shows them in the Czech form whatever the browser's language");
    }

    [Test]
    public void NoScreenUsesTheBrowsersSelect()
    {
        Assert.That(ComponentsWith(NativeSelect), Is.Empty, "a choice from a list goes through EcSelect");
    }

    private static List<string> ComponentsWith(Regex native)
    {
        var app = AppDirectory();

        return
        [
            .. Directory
                .EnumerateFiles(app, "*.razor", SearchOption.AllDirectories)
                .Where(path => native.IsMatch(File.ReadAllText(path)))
                .Select(path => Path.GetRelativePath(app, path)),
        ];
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

    [GeneratedRegex(@"<(?:select|InputSelect)\b", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex NativeSelect { get; }
}
