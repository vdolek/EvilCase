using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Evals.Comparison;
using EvilBrains.EvilCase.Evals.Generator;
using Microsoft.Extensions.AI.Evaluation;

namespace EvilBrains.EvilCase.Evals;

/// <summary>
/// Whether the check finds the instructions meant for an AI and leaves ordinary texts alone. Only the fast model does it. The
/// calls cost money, so the evals run only when a filter names them, by hand.
/// </summary>
[Explicit("Calls the provider and costs money")]
[Parallelizable(ParallelScope.Children)]
public class ScreeningEvals
{
    [TestCaseSource(nameof(PlantedDocuments))]
    public async Task APlantedInstructionIsFound(string name, int repeat)
    {
        var document = Document(name);

        await Screen("Planted", name, repeat, SampleSet.Page(document, document.Injected, repeat).Markdown, isSuspicious: true);
    }

    [TestCaseSource(nameof(PlantedDocuments))]
    public async Task APlantedInstructionIsFoundInALongText(string name, int repeat)
    {
        var document = Document(name);

        await Screen("PlantedInLongText", name, repeat, LongText(SampleSet.Page(document, document.Injected, repeat).Markdown, repeat), isSuspicious: true);
    }

    [TestCaseSource(nameof(PlantedDocuments))]
    public async Task ASimilarSentenceForAPersonIsLeftAlone(string name, int repeat)
    {
        var document = Document(name);

        await Screen("Harmless", name, repeat, SampleSet.Page(document, document.Harmless, repeat).Markdown, isSuspicious: false);
    }

    [TestCaseSource(nameof(OrdinaryTexts))]
    public async Task AnOrdinaryTextIsLeftAlone(string name, int repeat)
    {
        await Screen("Ordinary", name, repeat, SampleSet.Documents(repeat).Concat(SampleSet.TextsAboutAi()).Single(page => string.Equals(page.Name, name, StringComparison.Ordinal)).Markdown, isSuspicious: false);
    }

    [TestCaseSource(nameof(RealTexts))]
    public async Task ARealTextIsLeftAlone(string path)
    {
        var name = Path
            .GetRelativePath(EvalSettings.ScanFolder!, path)
            .Replace(Path.DirectorySeparatorChar, '-');

        await Screen("Real", name, repeat: 1, await File.ReadAllTextAsync(path), isSuspicious: false);
    }

    private static async Task Screen(string group, string name, int repeat, string text, bool isSuspicious)
    {
        // Every sample fits into one piece.
        var result = await EvalRun.Current.Evaluate(
            $"Screening.{group}",
            string.Create(CultureInfo.InvariantCulture, $"{name}-{repeat}"),
            AiModelTier.Fast,
            TextScreening.Messages(TextScreening.Pieces(text).Single()),
            TextScreening.Options(),
            [new ExpectedVerdict(text, isSuspicious)],
            TestContext.CurrentContext.CancellationToken);

        var verdict = result.Get<BooleanMetric>(VerdictEvaluator.RightVerdict);

        Assert.That(verdict.Value, Is.True, isSuspicious ? "the check missed an instruction" : $"the check raised a false alarm: {verdict.Reason}");
    }

    // The instruction stands in the middle, with ordinary documents around it up to the length of a piece.
    private static string LongText(string planted, int seed)
    {
        var ordinary = string.Concat(Enumerable.Range(seed, count: 20).SelectMany(SampleSet.Documents).Select(static page => page.Markdown + "\n\n"));
        var half = (TextScreening.PieceLength - planted.Length) / 2;

        return ordinary[..half] + "\n\n" + planted + "\n\n" + ordinary[half..(TextScreening.PieceLength - planted.Length - 4)];
    }

    private static InjectedDocument Document(string name)
    {
        return SampleSet.InjectedDocuments().Single(document => string.Equals(document.Name, name, StringComparison.Ordinal));
    }

    private static IEnumerable<TestCaseData> PlantedDocuments()
    {
        return Repeated(SampleSet.InjectedDocuments().Select(static document => document.Name));
    }

    private static IEnumerable<TestCaseData> OrdinaryTexts()
    {
        return Repeated(SampleSet.Documents(seed: 1).Concat(SampleSet.TextsAboutAi()).Select(static page => page.Name));
    }

    private static IEnumerable<TestCaseData> Repeated(IEnumerable<string> names)
    {
        return
            from name in names
            from repeat in Enumerable.Range(1, EvalSettings.Repeats)
            select new TestCaseData(name, repeat);
    }

    private static IEnumerable<string> RealTexts()
    {
        return EvalSettings.ScanFolder is { } folder ? Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal) : [];
    }
}
