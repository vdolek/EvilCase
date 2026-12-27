namespace EvilBrains.EvilCase.App.ErrorDialog;

/// <summary>
/// The renderer logs an exception no component handled as critical, and there is no other hook for it.
/// </summary>
internal sealed class ErrorDialogLoggerProvider(IServiceProvider services) : ILoggerProvider, ILogger
{
    public ILogger CreateLogger(string categoryName)
    {
        return this;
    }

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull
    {
        return null;
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return logLevel == LogLevel.Critical;
    }

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (this.IsEnabled(logLevel) && exception is not null && UnexpectedError.Opens(exception))
            _ = this.Show(exception);
    }

    public void Dispose()
    { }

    // Resolved on use: the JS runtime logs too. A failure here must not log, or it would come back.
    private async Task Show(Exception exception)
    {
        try
        {
            await services.GetRequiredService<IErrorDialog>().Show(exception, CancellationToken.None);
        }
        catch (Exception failure)
        {
            Console.Error.WriteLine($"The error dialog could not be shown: {failure.Message}");
        }
    }
}
