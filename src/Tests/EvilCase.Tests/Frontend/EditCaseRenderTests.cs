using System.Net;
using Bunit;
using EvilBrains.ApiClient;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.Cases;
using EvilBrains.EvilCase.Api.Contract.Labels;
using EvilBrains.EvilCase.App.Pages;
using EvilBrains.EvilCase.Domain.Cases;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute.ExceptionExtensions;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class EditCaseRenderTests
{
    [Test]
    public void TheEditFormRenders()
    {
        using var ctx = FrontendContext.Create();

        Serve(ctx, out var caseId);

        // A ValidationMessage outside the page's EditContext throws on render.
        var component = ctx.Render<EditCase>(parameters => parameters.Add(static page => page.CaseId, caseId));

        Assert.That(component.FindComponents<InputText>(), Is.Not.Empty);
    }

    [TestCase(HttpStatusCode.Conflict, """{"title":"Case number taken","status":409}""", "Spisovou značku už nese jiný spis. Zvolte jinou.")]
    [TestCase(
        HttpStatusCode.BadRequest,
        """{"title":"One or more validation errors occurred.","status":400,"errors":{"CaseNumber":["The case number must read EC/yyyyMMdd-nnn."]}}""",
        "Spisová značka musí mít tvar EC/RRRRMMDD-NNN, například EC/20260807-001.")]
    [TestCase(HttpStatusCode.Conflict, """{"title":"Unforeseen conflict","status":409}""", "Spis se nepodařilo uložit. Zkontrolujte zadané údaje a zkuste to znovu.")]
    [TestCase(HttpStatusCode.BadRequest, "not a problem", "Spis se nepodařilo uložit. Zkontrolujte zadané údaje a zkuste to znovu.")]
    public async Task ARejectedSaveSaysWhatTheProblemTitleNames(HttpStatusCode status, string body, string expected)
    {
        await using var ctx = FrontendContext.Create();

        var casesClient = Serve(ctx, out var caseId);
        casesClient
            .EditCase(caseId, Arg.Any<CaseEditRequest>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ApiException(status, body));

        var component = ctx.Render<EditCase>(parameters => parameters.Add(static page => page.CaseId, caseId));

        await component.Find(".ec-card-footer .ec-button-primary").ClickAsync(new MouseEventArgs());

        Assert.That(component.Find(".ec-form [role=alert]").TextContent, Is.EqualTo(expected));
    }

    private static ICasesClient Serve(BunitContext ctx, out Guid caseId)
    {
        caseId = Guid.CreateVersion7();

        var casesClient = Substitute.For<ICasesClient>();
        casesClient
            .GetCase(caseId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new CaseDetail
            {
                CaseId = caseId,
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
