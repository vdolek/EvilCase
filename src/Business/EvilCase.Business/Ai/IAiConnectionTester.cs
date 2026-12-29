namespace EvilBrains.EvilCase.Business.Ai;

public interface IAiConnectionTester
{
    /// <summary>
    /// Asks the provider for its models with the stored key. No model is called, so it costs nothing.
    /// </summary>
    public Task<AiConnectionTestResult> TestConnection(CancellationToken token);
}
