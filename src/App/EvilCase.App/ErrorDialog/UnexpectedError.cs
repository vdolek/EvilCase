using EvilBrains.EvilCase.Api.Client;
using Microsoft.JSInterop;

namespace EvilBrains.EvilCase.App.ErrorDialog;

internal static class UnexpectedError
{
    private static readonly string[] LostModuleMessages =
    [
        "Failed to fetch",
        "error loading dynamically imported module",
        "Importing a module script failed",
    ];

    /// <summary>
    /// A lost connection, a timeout and an abort are none; an API error response opens the dialog where it arrives.
    /// </summary>
    public static bool Opens(Exception exception)
    {
        return exception switch
        {
            AggregateException aggregate => aggregate.InnerExceptions.Any(Opens),
            OperationCanceledException or HttpRequestException or ApiException or JSDisconnectedException => false,
            JSException javascript => !LostModuleMessages.Any(message => javascript.Message.Contains(message, StringComparison.Ordinal)),
            _ => true,
        };
    }
}
