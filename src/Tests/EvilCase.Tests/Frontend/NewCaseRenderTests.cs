using System.Net;
using Bunit;
using EvilBrains.ApiClient;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Cases;
using EvilBrains.EvilCase.Api.Contract.Labels;
using EvilBrains.EvilCase.App.Pages;
using EvilBrains.EvilCase.Domain.Cases;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute.ExceptionExtensions;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class NewCaseRenderTests
{
    [Test]
    public void TheFormForARootCaseRenders()
    {
        using var ctx = FrontendContext.Create();

        Serve(ctx, Guid.CreateVersion7());

        var navigation = ctx.Services.GetRequiredService<NavigationManager>();

        navigation.NavigateTo("/cases/new");

        var component = ctx.Render<NewCase>();

        Assert.That(component.FindComponents<InputText>(), Is.Not.Empty);
    }

    [Test]
    public void TheFormForAChildCaseRenders()
    {
        using var ctx = FrontendContext.Create();

        var parentId = Guid.CreateVersion7();

        Serve(ctx, parentId);

        var navigation = ctx.Services.GetRequiredService<NavigationManager>();

        navigation.NavigateTo($"/cases/new?parent={parentId}");

        var component = ctx.Render<NewCase>();

        Assert.That(component.FindComponents<InputText>(), Is.Not.Empty);
    }

    [TestCase("""{"title":"Invalid parent","status":409}""", "Nadřízený spis už neexistuje.")]
    [TestCase("""{"title":"Unknown label","status":409}""", "Vybraný kontakt nebo štítek už neexistuje.")]
    [TestCase("""{"title":"Unforeseen conflict","status":409}""", "Spis se nepodařilo založit. Zkontrolujte zadané údaje a zkuste to znovu.")]
    public async Task ARejectedCreateSaysWhatTheProblemTitleNames(string body, string expected)
    {
        await using var ctx = new BunitContext();

        var casesClient = Serve(ctx, Guid.CreateVersion7());
        casesClient
            .CreateCase(Arg.Any<CreateCaseRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(HttpStatusCode.Conflict, body));

        ctx.Services.GetRequiredService<NavigationManager>().NavigateTo("/cases/new");

        var component = ctx.Render<NewCase>();

        await component.Find("#case-title").ChangeAsync(new ChangeEventArgs { Value = "Přestupek" });
        await component.Find(".ec-card-footer .ec-button-primary").ClickAsync(new MouseEventArgs());

        Assert.That(component.Find(".ec-form [role=alert]").TextContent, Is.EqualTo(expected));
    }

    private static ICasesClient Serve(BunitContext ctx, Guid parentId)
    {
        var casesClient = Substitute.For<ICasesClient>();
        casesClient
            .GetCase(parentId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new CaseDetail
            {
                CaseId = parentId,
                CaseNumber = "EC/20260821-001",
                Date = new DateOnly(2026, 8, 21),
                Title = "Přestupek",
                Status = CaseStatus.Active,
            }));

        var labelsClient = Substitute.For<ILabelsClient>();
        labelsClient
            .ListLabels(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new LabelListResponse { Items = [] }));

        ctx.Services.AddSingleton(casesClient);
        ctx.Services.AddSingleton(labelsClient);
        ctx.Services.AddSingleton(Substitute.For<IContactsClient>());

        return casesClient;
    }
}
