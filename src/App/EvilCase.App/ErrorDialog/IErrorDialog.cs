namespace EvilBrains.EvilCase.App.ErrorDialog;

internal interface IErrorDialog
{
    public Task SetVersion(string version, CancellationToken token);

    public Task Show(Exception exception, CancellationToken token);
}
