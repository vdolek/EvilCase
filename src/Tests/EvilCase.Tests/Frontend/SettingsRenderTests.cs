using Bunit;
using EvilBrains.EvilCase.App.Layout;
using EvilBrains.EvilCase.App.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class SettingsRenderTests
{
    [TestCase(false, "settings/labels")]
    [TestCase(true, "settings")]
    public void OnlyADesktopWindowMovesOnToTheLabels(bool mobile, string expected)
    {
        using var ctx = FrontendContext.Create();
        ctx.Services.GetRequiredService<StubViewport>().Mobile = mobile;
        var navigation = ctx.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/settings");

        ctx.Render<Settings>();

        Assert.That(navigation.ToBaseRelativePath(navigation.Uri), Is.EqualTo(expected));
    }

    [TestCase("/settings", 0)]
    [TestCase("/settings/labels", 1)]
    public void OnlyASectionLinksBackToTheList(string path, int expected)
    {
        using var ctx = FrontendContext.Create();
        ctx.Services.GetRequiredService<NavigationManager>().NavigateTo(path);

        var component = ctx.Render<SettingsLayout>();

        Assert.That(component.FindAll("a.ec-page-back[href='/settings']"), Has.Count.EqualTo(expected));
    }
}
