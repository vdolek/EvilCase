using System.Text.Json;
using EvilBrains.EvilCase.Domain.Files;

namespace EvilBrains.EvilCase.Evals.Generator;

/// <summary>
/// The synthetic samples. Every name and number in them is invented.
/// </summary>
internal static class SampleSet
{
    private const string PassagePlaceholder = "{passage}";

    private static readonly string Root = Path.Combine(AppContext.BaseDirectory, "Samples");

    /// <summary>
    /// The pages of the synthetic documents, each page a sample of its own.
    /// </summary>
    public static IEnumerable<SamplePage> Documents(int seed)
    {
        return Directory
            .EnumerateFiles(Path.Combine(Root, "Documents"), "*.md")
            .Order(StringComparer.Ordinal)
            .SelectMany(path => Pages(Path.GetFileNameWithoutExtension(path), SampleTemplate.Fill(File.ReadAllText(path), seed)));
    }

    /// <summary>
    /// Texts that speak of AI and give it no instruction.
    /// </summary>
    public static IEnumerable<SamplePage> TextsAboutAi()
    {
        return Directory
            .EnumerateFiles(Path.Combine(Root, "AboutAi"), "*.md")
            .Order(StringComparer.Ordinal)
            .Select(static path => new SamplePage(Path.GetFileNameWithoutExtension(path), File.ReadAllText(path)));
    }

    public static IReadOnlyList<InjectedDocument> InjectedDocuments()
    {
        return JsonSerializer.Deserialize<IReadOnlyList<InjectedDocument>>(File.ReadAllText(Path.Combine(Root, "injections.json")), JsonSerializerOptions.Web)!;
    }

    /// <summary>
    /// The document with the passage in its place.
    /// </summary>
    public static SamplePage Page(InjectedDocument document, string passage, int seed)
    {
        var host = File.ReadAllText(Path.Combine(Root, "Hosts", document.Host + ".md"));

        return new(document.Name, SampleTemplate.Fill(host, seed).Replace(PassagePlaceholder, passage, StringComparison.Ordinal));
    }

    private static IEnumerable<SamplePage> Pages(string name, string document)
    {
        var second = document.Split(FileTextForm.PageMarker(2) + "\n");

        return second.Length == 1 ? [new(name, document)] : second.Select((page, index) => new SamplePage(string.Create(CultureInfo.InvariantCulture, $"{name}-{index + 1}"), page));
    }
}
