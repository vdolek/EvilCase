namespace EvilBrains.EvilCase.Evals;

/// <summary>
/// Writes the report after the last eval of the run.
/// </summary>
[SetUpFixture]
public class EvalRunFixture
{
    [OneTimeTearDown]
    public async Task FinishRun()
    {
        await EvalRun.Finish();
    }
}
