using Bunit;
using EvilBrains.EvilCase.Api.Contract.Hosting;
using EvilBrains.EvilCase.App.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class UserMenuRenderTests
{
    [Test]
    public async Task TheVersionOpensTheDetailsOfTheBuild()
    {
        await using var ctx = FrontendContext.Create();
        ctx.AddAuthorization().SetAuthorized("spravce@example.cz");

        var component = ctx.Render<UserMenu>();

        await component.Find(".ec-avatar").ClickAsync(new MouseEventArgs());
        await component
            .FindAll("[role=menuitem]")
            .Single(static button => button.TextContent.Trim().StartsWith("Verze ", StringComparison.Ordinal))
            .ClickAsync(new MouseEventArgs());

        Assert.That(component.Find("dialog[aria-label='O aplikaci'] dd").TextContent, Is.EqualTo(BuildInfo.Current.Version));
    }

    [TestCase("Odhlásit se", false)]
    [TestCase("Odhlásit všechna zařízení", true)]
    public async Task ASignOutItemSignsOutItsScopeAndGoesToTheSignInPage(string item, bool everywhere)
    {
        await using var ctx = FrontendContext.Create();
        ctx.AddAuthorization().SetAuthorized("spravce@example.cz");
        var session = ctx.Services.GetRequiredService<StubAuthSession>();

        var navigation = ctx.Services.GetRequiredService<NavigationManager>();
        var component = ctx.Render<UserMenu>();

        await component.Find(".ec-avatar").ClickAsync(new MouseEventArgs());
        await component
            .FindAll("[role=menuitem]")
            .Single(button => string.Equals(button.TextContent.Trim(), item, StringComparison.Ordinal))
            .ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.SignOuts.Single(), Is.EqualTo(everywhere), "each item signs out its own scope");
            Assert.That(navigation.Uri, Does.EndWith("/login"));
        }
    }
}
