using Bunit;
using EvilBrains.EvilCase.App.Components.Ec;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace EvilBrains.EvilCase.Tests.Frontend;

public class EcSelectRenderTests
{
    private static readonly EcSelectOption<int?>[] Options = [new(Value: null, "Vše"), new(1, "Odeslané"), new(2, "Úřední"), new(3, "Osobní")];

    [Test]
    public async Task APickedOptionIsRaisedAndClosesTheList()
    {
        await using var ctx = FrontendContext.Create();
        var picked = new List<int?>();
        var component = Render(ctx, value: null, picked);

        await Field(component).ClickAsync(new MouseEventArgs());
        await component.FindAll("[role=option]")[2].ClickAsync(new MouseEventArgs());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(picked, Is.EqualTo([2]));
            Assert.That(component.FindAll("[role=option]"), Is.Empty);
        }
    }

    [Test]
    public async Task PickingTheChosenOptionAgainRaisesNoChange()
    {
        await using var ctx = FrontendContext.Create();
        var picked = new List<int?>();
        var component = Render(ctx, value: null, picked);

        await Field(component).ClickAsync(new MouseEventArgs());
        await component.Find("[role=option][aria-selected=true]").ClickAsync(new MouseEventArgs());

        Assert.That(picked, Is.Empty, "a list sorted by the picked column would turn its direction");
    }

    [TestCase("ArrowDown", 2)]
    [TestCase("ArrowUp", null)]
    [TestCase("End", 3)]
    [TestCase("o", 3)]
    [TestCase("u", 2)]
    public async Task AKeyMovesFromTheChosenOptionAndEnterPicks(string key, int? expected)
    {
        await using var ctx = FrontendContext.Create();
        var picked = new List<int?>();
        var component = Render(ctx, value: 1, picked);

        await Field(component).KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });
        await List(component).KeyDownAsync(new KeyboardEventArgs { Key = key });
        await List(component).KeyDownAsync(new KeyboardEventArgs { Key = "Enter" });

        Assert.That(picked, Is.EqualTo([expected]));
    }

    [TestCase("Escape")]
    [TestCase("Tab")]
    public async Task ALeftListKeepsTheValue(string key)
    {
        await using var ctx = FrontendContext.Create();
        var picked = new List<int?>();
        var component = Render(ctx, value: 1, picked);

        await Field(component).ClickAsync(new MouseEventArgs());
        await List(component).KeyDownAsync(new KeyboardEventArgs { Key = "ArrowDown" });
        await List(component).KeyDownAsync(new KeyboardEventArgs { Key = key });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(picked, Is.Empty);
            Assert.That(component.FindAll("[role=option]"), Is.Empty);
        }
    }

    private static AngleSharp.Dom.IElement Field(IRenderedComponent<EcSelect<int?>> component)
    {
        return component.Find("#chosen");
    }

    private static AngleSharp.Dom.IElement List(IRenderedComponent<EcSelect<int?>> component)
    {
        return component.Find("[role=listbox]");
    }

    private static IRenderedComponent<EcSelect<int?>> Render(BunitContext ctx, int? value, List<int?> picked)
    {
        return ctx.Render<EcSelect<int?>>(parameters => parameters
            .Add(static select => select.Title, "Stav")
            .Add(static select => select.Options, Options)
            .Add(static select => select.Value, value)
            .Add(static select => select.ValueChanged, EventCallback.Factory.Create<int?>(new object(), picked.Add))
            .AddUnmatched("id", "chosen"));
    }
}
