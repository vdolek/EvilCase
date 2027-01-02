using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.App.Auth;
using EvilBrains.EvilCase.App.Clipboard;
using EvilBrains.EvilCase.App.Components;
using EvilBrains.EvilCase.App.Files;
using EvilBrains.EvilCase.App.Navigation;
using Microsoft.AspNetCore.Components.WebAssembly.Services;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

/// <summary>
/// A bUnit context with loose JS interop and a stub behind every browser service; a test reads a
/// stub back by its own type from <c>Services</c>.
/// </summary>
internal static class FrontendContext
{
    public static BunitContext Create()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        AddStub<IBrowserFiles, StubBrowserFiles>(ctx);
        AddStub<IFilePreviews, StubFilePreviews>(ctx);
        AddStub<ITextEditors, StubTextEditors>(ctx);
        AddStub<ITextCompares, StubTextCompares>(ctx);
        AddStub<IMarkdownEditors, StubMarkdownEditors>(ctx);
        AddStub<IFileTransferClient, StubFileTransferClient>(ctx);
        AddStub<IBrowserHistory, StubBrowserHistory>(ctx);
        AddStub<IViewport, StubViewport>(ctx);
        AddStub<IClipboardWriter, StubClipboardWriter>(ctx);
        AddStub<IAuthSession, StubAuthSession>(ctx);
        ctx.Services.AddSingleton(UnsignedFiles());
        ctx.Services.AddSingleton(TextsWithoutHistory());
        ctx.Services.AddSingleton<LazyAssemblyLoader>();
        ctx.Services.AddTransient<IFilesStates, FilesStates>();
        ctx.Services.AddSingleton<IActFileHandoff, ActFileHandoff>();

        return ctx;
    }

    /// <summary>
    /// Every file without signers, as a PDF preview asks.
    /// </summary>
    private static IFileSignersClient UnsignedFiles()
    {
        var signers = Substitute.For<IFileSignersClient>();
        signers.ListFileSigners(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<CancellationToken>()).Returns(new FileSignersResponse { Signers = [] });

        return signers;
    }

    /// <summary>
    /// Texts with no version but the one a test answers with.
    /// </summary>
    private static IFileTextsClient TextsWithoutHistory()
    {
        var texts = Substitute.For<IFileTextsClient>();
        texts
            .ListFileTextVersions(Arg.Any<Guid>(), Arg.Any<int?>(), Arg.Any<string?>(), Arg.Any<CancellationToken>())
            .Returns(new FileTextVersionListResponse { Items = [] });

        return texts;
    }

    private static void AddStub<TService, TStub>(BunitContext ctx)
        where TService : class
        where TStub : class, TService
    {
        ctx.Services.AddSingleton<TStub>();
        ctx.Services.AddSingleton<TService>(static services => services.GetRequiredService<TStub>());
    }
}
