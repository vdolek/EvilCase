using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Hosting;
using EvilBrains.EvilCase.App.Auth;
using EvilBrains.EvilCase.App.Clipboard;
using EvilBrains.EvilCase.App.Components;
using EvilBrains.EvilCase.App.ErrorDialog;
using EvilBrains.EvilCase.App.Files;
using EvilBrains.EvilCase.App.Navigation;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

namespace EvilBrains.EvilCase.App;

// A named entry point rather than top-level statements: those compile to a Program in the global
// namespace, and the test project already has the host's.
internal static class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.RootComponents.Add<App>("#app");
        builder.RootComponents.Add<HeadOutlet>("head::after");

        // Below Warning the factory logs four events a request.
        builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);

        builder.Services.AddSingleton<IErrorDialog, ErrorDialogModule>();
        builder.Logging.Services.AddSingleton<ILoggerProvider, ErrorDialogLoggerProvider>();

        // One instance behind all three registrations.
        builder.Services.AddSingleton<ISessionStore, SessionStore>();
        builder.Services.AddSingleton<IEarlyRefresh, EarlyRefresh>();
        builder.Services.AddSingleton<EvilCaseAuthenticationStateProvider>();
        builder.Services.AddSingleton<AuthenticationStateProvider>(static services => services.GetRequiredService<EvilCaseAuthenticationStateProvider>());
        builder.Services.AddSingleton<IAuthSession>(static services => services.GetRequiredService<EvilCaseAuthenticationStateProvider>());
        builder.Services.AddTransient<AuthTokenHandler>();

        builder.Services.AddAuthorizationCore();
        builder.Services.AddCascadingAuthenticationState();

        // The app is served by the API host, so the API is same-origin.
        builder.Services.AddEvilCaseApiClient(
            new Uri(builder.HostEnvironment.BaseAddress),
            static client => client.AddHttpMessageHandler<AuthTokenHandler>());

        builder.Services.AddSingleton<IBrowserFiles, BrowserFiles>();
        builder.Services.AddSingleton<IFilePreviews, FilePreviews>();
        builder.Services.AddSingleton<ITextEditors, TextEditors>();
        builder.Services.AddSingleton<ITextCompares, TextCompares>();
        builder.Services.AddSingleton<IMarkdownEditors, MarkdownEditors>();
        builder.Services.AddSingleton<IBrowserHistory, BrowserHistory>();
        builder.Services.AddSingleton<IViewport, Viewport>();
        builder.Services.AddSingleton<IClipboardWriter, ClipboardWriter>();
        builder.Services.AddTransient<IFilesStates, FilesStates>();
        builder.Services.AddSingleton<IActFileHandoff, ActFileHandoff>();

        // The same handler chain as the generated clients, so the upload and the download carry the same authorization.
        // No timeout: the largest file takes longer than the default 100 s on a slow line.
        builder.Services
            .AddHttpClient<IFileTransferClient, FileTransferClient>(client =>
            {
                client.BaseAddress = new Uri(builder.HostEnvironment.BaseAddress);
                client.Timeout = Timeout.InfiniteTimeSpan;
            })
            .AddHttpMessageHandler<AuthTokenHandler>();

        var host = builder.Build();

        _ = host.Services.GetRequiredService<IErrorDialog>().SetVersion(BuildInfo.Current.Version, CancellationToken.None);
        await host.RunAsync();
    }
}
