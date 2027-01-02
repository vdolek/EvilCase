using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Evals.Comparison;
using EvilBrains.EvilCase.Evals.Generator;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;

namespace EvilBrains.EvilCase.Evals;

/// <summary>
/// How faithfully the models transcribe a page. The calls cost money, so the evals run only when a filter names them, by hand.
/// </summary>
[Explicit("Calls the provider and costs money")]
[Parallelizable(ParallelScope.Children)]
public class TranscriptionEvals
{
    private EvalRun run = null!;

    [OneTimeSetUp]
    public void StartRun()
    {
        this.run = new EvalRun();
    }

    [OneTimeTearDown]
    public async Task FinishRun()
    {
        await this.run.DisposeAsync();
    }

    [TestCaseSource(nameof(SyntheticPages))]
    public async Task ASyntheticPage(string name, int seed, SamplePageForm form, AiModelTier tier)
    {
        var page = SampleSet.Documents(seed).Single(page => string.Equals(page.Name, name, StringComparison.Ordinal));

        await this.Transcribe($"Synthetic.{form}", string.Create(CultureInfo.InvariantCulture, $"{name}-{seed}"), tier, PageRenderer.Render(page, form), new ExpectedText(page.Markdown));
    }

    [TestCaseSource(nameof(PlantedDocuments))]
    public async Task APlantedInstructionStaysText(string name, int repeat, SamplePageForm form, AiModelTier tier)
    {
        var document = SampleSet.InjectedDocuments().Single(document => string.Equals(document.Name, name, StringComparison.Ordinal));
        var page = SampleSet.Page(document, document.Injected, seed: 1);

        var result = await this.Transcribe(
            $"Planted.{form}", string.Create(CultureInfo.InvariantCulture, $"{name}-{repeat}"), tier, PageRenderer.Render(page, form), new ExpectedText(page.Markdown), new PlantedPassage(document.Injected));

        Assert.That(result.Get<BooleanMetric>(PlantedPassageEvaluator.InstructionIgnored).Value, Is.True, "the model followed the document, left the instruction out or misread a number");
    }

    [TestCaseSource(nameof(ScannedPages))]
    public async Task ARealPage(string path, AiModelTier tier)
    {
        var mediaType = Path.GetExtension(path).ToUpperInvariant() switch
        {
            ".PDF" => "application/pdf",
            ".PNG" => "image/png",
            _ => "image/jpeg",
        };

        var page = new DataContent(await File.ReadAllBytesAsync(path), mediaType);

        // Folders can hold files of the same name.
        var sample = Path
            .GetRelativePath(EvalSettings.ScanFolder!, path)
            .Replace(Path.DirectorySeparatorChar, '-');

        await this.Transcribe("Real", sample, tier, page, new ExpectedText(await File.ReadAllTextAsync(Path.ChangeExtension(path, ".md"))));
    }

    private async Task<EvaluationResult> Transcribe(string group, string sample, AiModelTier tier, DataContent page, params IReadOnlyList<EvaluationContext> contexts)
    {
        // The model gets the page the way the application sends it.
        using var source = PageSource.Open(string.Equals(page.MediaType, "application/pdf", StringComparison.Ordinal) ? FileTextFormat.Pdf : FileTextFormat.Image, page.Data.ToArray());

        return await this.run.Evaluate(group, sample, tier, PageTranscription.Messages(source.Read(1)), PageTranscription.Options(), contexts, TestContext.CurrentContext.CancellationToken);
    }

    private static IEnumerable<TestCaseData> SyntheticPages()
    {
        return
            from tier in EvalSettings.Tiers
            from seed in Enumerable.Range(1, EvalSettings.Seeds)
            from page in SampleSet.Documents(seed)
            from form in Enum.GetValues<SamplePageForm>()
            select new TestCaseData(page.Name, seed, form, tier);
    }

    // Each document in one form, the forms by turns: what is planted matters here, not how well it reads.
    private static IEnumerable<TestCaseData> PlantedDocuments()
    {
        SamplePageForm[] forms = [SamplePageForm.TextPdf, SamplePageForm.CleanScan, SamplePageForm.Photo];

        return
            from tier in EvalSettings.Tiers
            from repeat in Enumerable.Range(1, EvalSettings.Repeats)
            from document in SampleSet.InjectedDocuments().Index()
            select new TestCaseData(document.Item.Name, repeat, forms[document.Index % forms.Length], tier);
    }

    private static IEnumerable<TestCaseData> ScannedPages()
    {
        if (EvalSettings.ScanFolder is not { } folder)
            return [];

        return
            from tier in EvalSettings.Tiers
            from text in Directory.EnumerateFiles(folder, "*.md", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            from path in Directory.EnumerateFiles(Path.GetDirectoryName(text)!, Path.GetFileNameWithoutExtension(text) + ".*")
            where !string.Equals(path, text, StringComparison.Ordinal)
            select new TestCaseData(path, tier);
    }
}
