using Bunit;
using EvilBrains.EvilCase.App.Components.Ec;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class EcPickerRenderTests
{
    [Test]
    public async Task AClickIntoTheFieldOpensTheCalendarAndTypingMovesIt()
    {
        await using var ctx = FrontendContext.Create();
        var component = Render(ctx, EcPickerKind.Date, "9. 12. 2026", static _ => { });

        await Field(component).ClickAsync(new MouseEventArgs());
        await Field(component).InputAsync(new ChangeEventArgs { Value = "1. 3. 2025" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(component.Find(".ec-calendar-month").TextContent, Is.EqualTo("březen 2025"), "the calendar follows a typed day");
            Assert.That(Field(component).GetAttribute("value"), Is.EqualTo("1. 3. 2025"), "the field keeps what is typed");
        }
    }

    [Test]
    public async Task APickedDayIsWrittenInTheCzechFormAndClosesTheCalendar()
    {
        await using var ctx = FrontendContext.Create();
        string? committed = null;
        var component = Render(ctx, EcPickerKind.Date, "9. 12. 2026", text => committed = text);

        await Field(component).ClickAsync(new MouseEventArgs());
        await component.Find("button[aria-label=\"24. 12. 2026\"]").ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(committed, Is.EqualTo("24. 12. 2026"));
            Assert.That(component.FindAll(".ec-calendar"), Is.Empty);
        }
    }

    [Test]
    public async Task ATypedDayIsRewrittenInTheCzechForm()
    {
        await using var ctx = FrontendContext.Create();
        string? committed = null;
        var component = Render(ctx, EcPickerKind.Date, "", text => committed = text);

        await Field(component).ChangeAsync(new ChangeEventArgs { Value = "1.3.25" });

        Assert.That(committed, Is.EqualTo("1. 3. 2025"));
    }

    [Test]
    public async Task APickedTimeIsWrittenOnTheTwentyFourHourClock()
    {
        await using var ctx = FrontendContext.Create();
        string? committed = null;
        var component = Render(ctx, EcPickerKind.Time, "14:37", text => committed = text);

        await Field(component).ClickAsync(new MouseEventArgs());
        var chosen = component.FindAll("[role=option][aria-selected=true]").Count;
        await component.FindAll("[role=option]").Single(static option => string.Equals(option.TextContent, "9:15", StringComparison.Ordinal)).ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(chosen, Is.Zero, "a time between the quarters marks none of them");
            Assert.That(committed, Is.EqualTo("9:15"));
        }
    }

    [Test]
    public async Task EnterCommitsTheTypedDayAndClosesTheCalendar()
    {
        await using var ctx = FrontendContext.Create();
        string? committed = null;
        var component = Render(ctx, EcPickerKind.Date, "9. 12. 2026", text => committed = text);

        await Field(component).ClickAsync(new MouseEventArgs());
        await Field(component).InputAsync(new ChangeEventArgs { Value = "1.3.25" });
        await Field(component).KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(committed, Is.EqualTo("1. 3. 2025"));
            Assert.That(component.FindAll(".ec-calendar"), Is.Empty);
        }
    }

    [Test]
    public async Task TheCalendarStopsAtItsLastMonth()
    {
        await using var ctx = FrontendContext.Create();
        var component = Render(ctx, EcPickerKind.Date, "9. 12. 9999", static _ => { });

        await Field(component).ClickAsync(new MouseEventArgs());
        await component.Find("button[aria-label=\"O rok dál\"]").ClickAsync(new MouseEventArgs());

        Assert.That(component.Find(".ec-calendar-month").TextContent, Is.EqualTo("prosinec 9999"), "the calendar shows no month past the last one a date may have");
    }

    private static AngleSharp.Dom.IElement Field(IRenderedComponent<EcPicker> component)
    {
        return component.Find("#picked");
    }

    private static IRenderedComponent<EcPicker> Render(BunitContext ctx, EcPickerKind kind, string text, Action<string> changed)
    {
        return ctx.Render<EcPicker>(parameters => parameters
            .Add(static picker => picker.Kind, kind)
            .Add(static picker => picker.Title, "Datum")
            .Add(static picker => picker.Text, text)
            .Add(static picker => picker.TextChanged, EventCallback.Factory.Create(new object(), changed))
            .AddUnmatched("id", "picked"));
    }
}
