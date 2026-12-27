using Bunit;
using EvilBrains.EvilCase.App.Layout;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class UserMenuRenderTests
{
    [Test]
    public async Task SigningOutFromTheMenuSignsOutThisDeviceAndGoesToTheSignInPage()
    {
        await using var ctx = FrontendContext.Create();
        ctx.AddAuthorization().SetAuthorized("spravce@example.cz");
        var session = ctx.Services.GetRequiredService<StubAuthSession>();

        var navigation = ctx.Services.GetRequiredService<NavigationManager>();
        var component = ctx.Render<UserMenu>();

        await component.Find(".ec-avatar").ClickAsync(new MouseEventArgs());
        await component.Find("[role=menuitem]").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.SignOuts.Single(), Is.False, "the menu signs out only this device");
            Assert.That(navigation.Uri, Does.EndWith("/login"));
        }
    }
}
