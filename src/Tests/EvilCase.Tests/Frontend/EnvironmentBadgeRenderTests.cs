using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Hosting;
using EvilBrains.EvilCase.App.Layout;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class EnvironmentBadgeRenderTests
{
    [Test]
    public void AnEnvironmentOtherThanProductionShowsItsName()
    {
        using var ctx = FrontendContext.Create();

        var component = Render(ctx, new EnvironmentInfo { Name = "Staging", IsProduction = false });

        Assert.That(component.Find(".ec-badge").TextContent.Trim(), Is.EqualTo("Staging"));
    }

    [Test]
    public void ProductionShowsNothing()
    {
        using var ctx = FrontendContext.Create();

        var component = Render(ctx, new EnvironmentInfo { Name = "Production", IsProduction = true });

        Assert.That(component.Markup.Trim(), Is.Empty);
    }

    private static IRenderedComponent<EnvironmentBadge> Render(BunitContext ctx, EnvironmentInfo environment)
    {
        var client = Substitute.For<IEnvironmentClient>();
        client.GetEnvironment().Returns(environment);
        ctx.Services.AddSingleton(client);

        return ctx.Render<EnvironmentBadge>();
    }
}
