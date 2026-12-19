using Bunit;
using EvilBrains.EvilCase.App.Layout;
using EvilBrains.EvilCase.App.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class SettingsExportRenderTests
{
    [Test]
    public void TheExportSectionRendersAsTheCurrentSection()
    {
        using var ctx = FrontendContext.Create();
        var navigation = ctx.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/settings/export");

        var component = ctx.Render<SettingsLayout>(static parameters => parameters.Add(
            static layout => layout.Body,
            static builder =>
            {
                builder.OpenComponent<SettingsExport>(0);
                builder.CloseComponent();
            }));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find("[aria-current=page]").TextContent.Trim(), Is.EqualTo("Export"), "the nav marks only the section shown");
            Assert.That(component.FindAll(".ec-export-action .ec-button"), Has.Count.EqualTo(1));
        }
    }
}
