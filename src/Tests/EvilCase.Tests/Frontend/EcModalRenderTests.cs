using Bunit;
using EvilBrains.EvilCase.App.Components.Ec;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class EcModalRenderTests
{
    [Test]
    public async Task ADragFromTheContentToTheBackdropKeepsTheDialogOpen()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        bool? raised = null;
        var component = RenderOpen(ctx, value => raised = value);

        await component.Find("button.content").TriggerEventAsync("onpointerdown", new PointerEventArgs());
        await component.Find("dialog").ClickAsync(new MouseEventArgs());

        Assert.That(raised, Is.Null);
    }

    [Test]
    public async Task TheCloseButtonOfAGuardedDialogAsksItsOwnerAndLeavesItOpen()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        bool? raised = null;
        var requested = 0;
        var component = RenderGuarded(ctx, value => raised = value, () => requested++);

        await component.Find(".ec-modal-header button[aria-label=Zavřít]").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(requested, Is.EqualTo(1));
            Assert.That(raised, Is.Null, "the owner closes a guarded dialog");
        }
    }

    [Test]
    public async Task AClickOnTheBackdropOfAGuardedDialogAsksItsOwner()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        bool? raised = null;
        var requested = 0;
        var component = RenderGuarded(ctx, value => raised = value, () => requested++);

        await component.Find("dialog").TriggerEventAsync("onpointerdown", new PointerEventArgs());
        await component.Find("dialog").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(requested, Is.EqualTo(1));
            Assert.That(raised, Is.Null, "the owner closes a guarded dialog");
        }
    }

    [Test]
    public async Task EscapeOnAGuardedDialogAsksItsOwner()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        bool? raised = null;
        var requested = 0;
        var component = RenderGuarded(ctx, value => raised = value, () => requested++);

        await component.InvokeAsync(component.Instance.NotifyCloseRequested);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(requested, Is.EqualTo(1));
            Assert.That(raised, Is.Null, "the owner closes a guarded dialog");
        }
    }

    [Test]
    public async Task AGuardedDialogTheBrowserClosedAnywayAsksItsOwnerAndOpensAgain()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var module = ctx.JSInterop.SetupModule("./js/ec-modal.js");
        bool? raised = null;
        var requested = 0;
        var component = RenderGuarded(ctx, value => raised = value, () => requested++);

        await component.InvokeAsync(component.Instance.NotifyClosed);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(requested, Is.EqualTo(1));
            Assert.That(raised, Is.Null, "the owner closes a guarded dialog");
            Assert.That(module.Invocations["openModal"], Has.Count.EqualTo(2), "the dialog opens again until its owner closes it");
        }
    }

    [Test]
    public async Task ADialogRemovedWhileOpenLetsThePageScroll()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var scrollLock = ctx.JSInterop
            .SetupModule("./js/ec-modal.js")
            .SetupModule("openModal", static _ => true);
        RenderOpen(ctx, static _ => { });

        await ctx.DisposeComponentsAsync();

        scrollLock.VerifyInvoke("release");
    }

    [Test]
    public async Task AMaximizedDialogOpenedAgainStartsAtTheNormalSize()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var component = ctx.Render<EcModal>(static parameters => parameters
            .Add(static modal => modal.Title, "Poznámky.txt")
            .Add(static modal => modal.Large, value: true)
            .Add(static modal => modal.Maximizable, value: true)
            .Add(static modal => modal.Open, value: true));

        await component.Find(".ec-modal-header button[aria-label=Maximalizovat]").ClickAsync(new MouseEventArgs());

        var maximized = component.Find(".ec-modal-header button[aria-pressed]").GetAttribute("aria-label");

        component.Render(static parameters => parameters.Add(static modal => modal.Open, value: false));
        component.Render(static parameters => parameters.Add(static modal => modal.Open, value: true));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(maximized, Is.EqualTo("Obnovit velikost"));
            Assert.That(component.Find(".ec-modal-header button[aria-pressed]").GetAttribute("aria-label"), Is.EqualTo("Maximalizovat"), "every opening starts at the normal size");
        }
    }

    [Test]
    public async Task AHostedFrameSharesTheDialogAndTheSizeOfItsHost()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var component = RenderHosting(ctx, static _ => { }, static () => { });

        await component.Find(".ec-modal-header button[aria-label=Maximalizovat]").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.FindAll("dialog"), Has.Count.EqualTo(1), "a hosted frame brings no dialog of its own");
            Assert.That(component.Find("dialog").ClassList, Does.Contain("ec-modal-maximized"), "the frame's maximize is the host's");
            Assert.That(component.Find(".ec-modal-header button[aria-pressed]").GetAttribute("aria-pressed"), Is.EqualTo("true"), "the button shows the window's state");
        }
    }

    [Test]
    public async Task TheCloseOfAHostingDialogGoesToTheFrameShown()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        bool? raised = null;
        var requested = 0;
        var component = RenderHosting(ctx, value => raised = value, () => requested++);

        await component.InvokeAsync(component.Instance.NotifyCloseRequested);
        await component.Find("dialog").TriggerEventAsync("onpointerdown", new PointerEventArgs());
        await component.Find("dialog").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(requested, Is.EqualTo(2), "Escape and the backdrop ask the frame, which may be guarding unsaved changes");
            Assert.That(raised, Is.Null, "the host does not close past its frame");
        }
    }

    [Test]
    public async Task ASwitchOfFramesSendsTheCloseToTheNewFrameAndNamesTheDialogAfterIt()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;

        var asked = new List<string>();
        var shown = "strom";
        var component = ctx.Render<EcModal>(parameters => parameters
            .Add(static modal => modal.Title, "Soubory spisu")
            .Add(static modal => modal.Hosting, value: true)
            .Add(static modal => modal.Open, value: true)
            .Add(
                static modal => modal.ChildContent,
                builder =>
                {
                    var name = shown;

                    builder.OpenComponent<EcModal>(0);
                    builder.SetKey(name);
                    builder.AddComponentParameter(1, nameof(EcModal.Title), name);
                    builder.AddComponentParameter(2, nameof(EcModal.Hosted), value: true);
                    builder.AddComponentParameter(3, nameof(EcModal.Open), value: true);
                    builder.AddComponentParameter(4, nameof(EcModal.OnCloseRequest), EventCallback.Factory.Create(ctx, () => asked.Add(name)));
                    builder.CloseComponent();
                }));

        shown = "priloha.pdf";
        component.Render(static parameters => parameters.Add(static modal => modal.Hosting, value: true));

        await component.InvokeAsync(component.Instance.NotifyCloseRequested);
        await component.Find(".ec-modal-header button[aria-label=Zavřít]").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(asked, Is.EqualTo(["priloha.pdf", "priloha.pdf"]), "the frame that replaced the first one is the one asked");
            Assert.That(component.Find("dialog").GetAttribute("aria-label"), Is.EqualTo("priloha.pdf"), "the dialog is named by the frame it shows");
        }
    }

    private static IRenderedComponent<EcModal> RenderHosting(BunitContext ctx, Action<bool> openChanged, Action closeRequest)
    {
        return ctx.Render<EcModal>(parameters => parameters
            .Add(static modal => modal.Title, "Soubory spisu")
            .Add(static modal => modal.Large, value: true)
            .Add(static modal => modal.Maximizable, value: true)
            .Add(static modal => modal.Hosting, value: true)
            .Add(static modal => modal.Open, value: true)
            .Add(static modal => modal.OpenChanged, openChanged)
            .Add(
                static modal => modal.ChildContent,
                builder =>
                {
                    builder.OpenComponent<EcModal>(0);
                    builder.AddComponentParameter(1, nameof(EcModal.Title), "priloha.pdf");
                    builder.AddComponentParameter(2, nameof(EcModal.Hosted), value: true);
                    builder.AddComponentParameter(3, nameof(EcModal.Maximizable), value: true);
                    builder.AddComponentParameter(4, nameof(EcModal.Open), value: true);
                    builder.AddComponentParameter(5, nameof(EcModal.OnCloseRequest), EventCallback.Factory.Create(ctx, closeRequest));
                    builder.CloseComponent();
                }));
    }

    private static IRenderedComponent<EcModal> RenderGuarded(BunitContext ctx, Action<bool> openChanged, Action closeRequest)
    {
        return ctx.Render<EcModal>(parameters => parameters
            .Add(static modal => modal.Title, "Poznámky.txt")
            .Add(static modal => modal.Open, value: true)
            .Add(static modal => modal.OpenChanged, openChanged)
            .Add(static modal => modal.OnCloseRequest, closeRequest));
    }

    private static IRenderedComponent<EcModal> RenderOpen(BunitContext ctx, Action<bool> openChanged)
    {
        return ctx.Render<EcModal>(parameters => parameters
            .Add(static modal => modal.Title, "Nový kontakt")
            .Add(static modal => modal.Open, value: true)
            .Add(
                static modal => modal.ChildContent,
                static builder =>
                {
                    builder.OpenElement(0, "button");
                    builder.AddAttribute(1, "class", "content");
                    builder.AddAttribute(2, "onpointerdown", static () => { });
                    builder.AddAttribute(3, "onclick", static () => { });
                    builder.CloseElement();
                })
            .Add(static modal => modal.OpenChanged, openChanged));
    }
}
