using System.Net;
using System.Text.Json;
using Bunit;
using EvilBrains.EvilCase.Api.Client;
using EvilBrains.EvilCase.Api.Contract.User;
using EvilBrains.EvilCase.App.Layout;
using EvilBrains.EvilCase.App.Pages;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class AccountSettingsRenderTests
{
    private const string Current = "current-password";

    private const string New = "a-new-long-password";

    [Test]
    public async Task TheAccountSectionRendersAsTheCurrentSection()
    {
        await using var ctx = Context(Substitute.For<IAuthClient>());
        ctx.Services.GetRequiredService<NavigationManager>().NavigateTo("/settings/account");

        var component = ctx.Render<SettingsLayout>(static parameters => parameters.Add(
            static layout => layout.Body,
            static builder =>
            {
                builder.OpenComponent<AccountSettings>(0);
                builder.CloseComponent();
            }));

        Assert.That(component.Find("[aria-current=page]").TextContent.Trim(), Is.EqualTo("Účet"), "the nav marks only the section shown");
    }

    [Test]
    public async Task DifferentNewPasswordsAreNotSent()
    {
        var client = Substitute.For<IAuthClient>();
        await using var ctx = Context(client);
        var component = ctx.Render<AccountSettings>();

        await Submit(component, Current, New, New + "x");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find(".ec-field-error .validation-message:not([hidden])").TextContent, Is.EqualTo("Nová hesla se neshodují."));
            Assert.That(client.ReceivedCalls(), Is.Empty);
        }
    }

    [Test]
    public async Task AWrongCurrentPasswordIsShownAtItsField()
    {
        var client = Substitute.For<IAuthClient>();
        client
            .ChangePassword(Arg.Any<ChangePasswordRequest>(), Arg.Any<CancellationToken>())
            .Returns(static _ => Task.FromException(new ApiException(
                HttpStatusCode.BadRequest,
                JsonSerializer.Serialize(new { errors = new { CurrentPassword = new[] { UserProblems.WrongPasswordDetail } } }))));
        await using var ctx = Context(client);
        var component = ctx.Render<AccountSettings>();

        await Submit(component, Current, New, New);

        Assert.That(component.Find(".ec-field-error .validation-message:not([hidden])").TextContent, Is.EqualTo("Současné heslo nesouhlasí."));
    }

    [Test]
    public async Task AChangedPasswordIsAnnouncedAndTheFieldsAreCleared()
    {
        var client = Substitute.For<IAuthClient>();
        await using var ctx = Context(client);
        var component = ctx.Render<AccountSettings>();

        await Submit(component, Current, New, New);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find("[role=status]").TextContent.Trim(), Does.StartWith("Heslo je změněné."));
            Assert.That(component.FindAll("input").Select(static input => input.GetAttribute("value")), Has.All.Null.Or.Empty);
        }
    }

    [Test]
    public async Task SigningOutEverywhereIsConfirmedFirst()
    {
        await using var ctx = Context(Substitute.For<IAuthClient>());
        var session = ctx.Services.GetRequiredService<StubAuthSession>();
        var component = ctx.Render<AccountSettings>();

        await component.Find(".ec-account-devices .ec-button").ClickAsync(new MouseEventArgs());

        Assert.That(session.SignOuts, Is.Empty, "nothing is signed out before the confirmation");

        await component
            .FindAll("dialog .ec-button")
            .Single(static button => string.Equals(button.TextContent.Trim(), "Odhlásit všude", StringComparison.Ordinal))
            .ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.SignOuts.Single(), Is.True, "every device is signed out");
            Assert.That(ctx.Services.GetRequiredService<NavigationManager>().Uri, Does.EndWith("/login"));
        }
    }

    [Test]
    public async Task AFailedSignOutEverywhereIsReportedAndStaysOnThePage()
    {
        await using var ctx = Context(Substitute.For<IAuthClient>());
        ctx.Services.GetRequiredService<StubAuthSession>().SignOutFailure = new HttpRequestException("offline");
        var component = ctx.Render<AccountSettings>();

        await SignOutEverywhere(component);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find("dialog [role=alert]").TextContent.Trim(), Is.EqualTo("Odhlášení ze všech zařízení se nepodařilo. Zkuste to znovu."));
            Assert.That(ctx.Services.GetRequiredService<NavigationManager>().Uri, Does.Not.EndWith("/login"), "the other devices are still signed in");
        }
    }

    private static async Task SignOutEverywhere(IRenderedComponent<AccountSettings> component)
    {
        await component.Find(".ec-account-devices .ec-button").ClickAsync(new MouseEventArgs());
        await component
            .FindAll("dialog .ec-button")
            .Single(static button => string.Equals(button.TextContent.Trim(), "Odhlásit všude", StringComparison.Ordinal))
            .ClickAsync(new MouseEventArgs());
    }

    private static BunitContext Context(IAuthClient client)
    {
        var ctx = FrontendContext.Create();
        ctx.Services.AddSingleton(client);

        return ctx;
    }

    private static async Task Submit(IRenderedComponent<AccountSettings> component, string current, string newPassword, string again)
    {
        await component.Find("#account-current-password").ChangeAsync(new ChangeEventArgs { Value = current });
        await component.Find("#account-new-password").ChangeAsync(new ChangeEventArgs { Value = newPassword });
        await component.Find("#account-new-password-again").ChangeAsync(new ChangeEventArgs { Value = again });
        await component.Find("form").SubmitAsync();
    }
}
