using Bunit;
using EvilBrains.EvilCase.Api.Contract.Hosting;
using EvilBrains.EvilCase.App.Layout;
using Microsoft.AspNetCore.Components.Web;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class AppVersionRenderTests
{
    [Test]
    public async Task TheVersionOpensTheDetailsOfTheBuild()
    {
        await using var ctx = FrontendContext.Create();

        var component = ctx.Render<AppVersion>();
        await component.Find("button[aria-haspopup=dialog]").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.FindComponent<App.Components.Ec.EcModal>().Instance.Open, Is.True);
            Assert.That(component.Find("dialog[aria-label=EvilCase]").TextContent, Does.Contain($"Verze {BuildInfo.Current.Version}"));
        }
    }
}
