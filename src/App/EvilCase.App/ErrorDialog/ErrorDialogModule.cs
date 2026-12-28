using Microsoft.JSInterop;

namespace EvilBrains.EvilCase.App.ErrorDialog;

internal sealed class ErrorDialogModule(IJSRuntime jsRuntime) : JsModule(jsRuntime, "./js/error-dialog.js"), IErrorDialog
{
    // The start does not wait for this: a script that failed to load costs the version row only.
    public async Task SetVersion(string version, CancellationToken token)
    {
        try
        {
            await this.InvokeVoid("setVersion", token, version);
        }
        catch (JSException exception)
        {
            Console.Error.WriteLine($"The error dialog got no version: {exception.Message}");
        }
    }

    public async Task Show(Exception exception, CancellationToken token)
    {
        await this.InvokeVoid("showBrowserError", token, exception.GetType().Name, exception.Message, exception.ToString());
    }
}
