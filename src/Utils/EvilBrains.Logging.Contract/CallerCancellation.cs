namespace EvilBrains.Logging.Contract;

/// <summary>
/// The caller's token, carried on the request: HttpClient hands its handlers a token linked with its
/// timeout, so a handler cannot tell a cancellation the caller requested from a timeout.
/// </summary>
public static class CallerCancellation
{
    private static readonly HttpRequestOptionsKey<CancellationToken> TokenKey = new("EvilBrains.Logging.Contract.CallerToken");

    public static void Attach(HttpRequestMessage request, CancellationToken token)
    {
        request.Options.Set(TokenKey, token);
    }

    public static bool IsRequested(HttpRequestMessage request)
    {
        return request.Options.TryGetValue(TokenKey, out var token) && token.IsCancellationRequested;
    }
}
