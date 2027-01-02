using System.Collections.Concurrent;
using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Evals.Comparison;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.AI.Evaluation;
using Microsoft.Extensions.AI.Evaluation.Reporting;
using Microsoft.Extensions.AI.Evaluation.Reporting.Formats.Html;
using Microsoft.Extensions.AI.Evaluation.Reporting.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Evals;

/// <summary>
/// The run of the evals: the models of the application's offer, the results and the report.
/// </summary>
internal sealed class EvalRun : IAsyncDisposable
{
    private static readonly Lazy<EvalRun> Shared = new(static () => new EvalRun());

    private readonly ServiceProvider services;

    private readonly ReportingConfiguration reporting;

    private readonly ConcurrentBag<EvalResult> results = [];

    private EvalRun()
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .Build();

        this.services = new ServiceCollection()
            .AddLogging()
            .AddSingleton<IConfiguration>(configuration)
            .AddEvilCaseAi()
            .BuildServiceProvider();

        this.reporting = DiskBasedReportingConfiguration.Create(
            EvalSettings.ResultFolder,
            [new TranscriptEvaluator(), new PlantedPassageEvaluator(), new VerdictEvaluator()],
            enableResponseCaching: false,
            executionName: TimeProvider.System.GetUtcNow().ToString("yyyyMMdd'T'HHmmss", CultureInfo.InvariantCulture));
    }

    public static EvalRun Current => Shared.Value;

    public static async Task Finish()
    {
        if (Shared.IsValueCreated)
            await Current.DisposeAsync();
    }

    /// <summary>
    /// Asks the model and stores how it did. The report groups the scenarios by the dots in <paramref name="group"/>.
    /// </summary>
    public async Task<EvaluationResult> Evaluate(
        string group, string sample, AiModelTier tier, IReadOnlyList<ChatMessage> messages, ChatOptions options, IReadOnlyList<EvaluationContext> contexts, CancellationToken token)
    {
        var gateway = this.services.GetRequiredService<IAiGateway>();
        var offer = gateway.GetOffer(AiProvider.Anthropic);
        var model = offer.FindModel(tier == AiModelTier.Fast ? offer.DefaultFastModel : offer.DefaultStrongModel)!;

        using var client = gateway.CreateChatClient(AiProvider.Anthropic, EvalSettings.ApiKey ?? throw new IgnoreException("EVILCASE_AI_TEST_KEY is not set."), model.Id);

        var response = await client.GetResponseAsync(messages, options, token);
        var cost = AiPricing.Cost(model, gateway.ReadTokens(AiProvider.Anthropic, response.Usage!));

        await using var scenario = await this.reporting.CreateScenarioRunAsync($"{group}.{model.Name}", sample, additionalTags: [model.Name], cancellationToken: token);

        // The page itself stays out of the stored result; a picture would make the report unreadable.
        var result = await scenario.EvaluateAsync([], response, contexts, token);

        this.results.Add(new()
        {
            Group = group,
            Model = model.Name,
            FinishReason = response.FinishReason,
            Cost = cost,
            Comparison = contexts.OfType<ExpectedText>().SingleOrDefault() is { } expected ? TranscriptComparison.Of(expected.Text, response.Text) : null,
            IsRightVerdict = result.TryGet<BooleanMetric>(VerdictEvaluator.RightVerdict, out var verdict) ? verdict.Value : null,
        });

        return result;
    }

    /// <summary>
    /// Writes the report with every answer and the summary with the numbers alone.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await this.services.DisposeAsync();

        if (this.results.IsEmpty)
            return;

        var stored = new List<ScenarioRunResult>();

        await foreach (var result in this.reporting.ResultStore.ReadResultsAsync(this.reporting.ExecutionName))
            stored.Add(result);

        await new HtmlReportWriter(Path.Combine(EvalSettings.ResultFolder, "report.html")).WriteReportAsync(stored);

        var summary = EvalSummary.Of([.. this.results]);

        await File.WriteAllTextAsync(Path.Combine(EvalSettings.ResultFolder, "summary.md"), summary);
        await TestContext.Progress.WriteLineAsync(summary);
    }
}
