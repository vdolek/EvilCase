namespace EvilBrains.EvilCase.Tests.Frontend;

public class ScrollLockLibraryTests
{
    // Prints whether the page is locked after each step, with a stub of the page.
    private const string Script = """
        const classes = new Set();
        globalThis.document = { documentElement: { classList: { add: (name) => classes.add(name), remove: (name) => classes.delete(name) } } };
        globalThis.location = { href: 'https://evil.test/' };
        globalThis.window = { scrollX: 0, scrollY: 0, scrollTo: () => {} };
        const { lockScroll, unlockScroll } = await import(process.argv[1]);
        const modal = {};
        const error = {};
        const locked = [];
        lockScroll(modal);
        lockScroll(error);
        unlockScroll(error);
        locked.push(classes.has('ec-scroll-locked'));
        unlockScroll(modal);
        locked.push(classes.has('ec-scroll-locked'));
        console.log(JSON.stringify(locked));
        """;

    [Test]
    public async Task ADialogClosedOverAnotherLeavesThePageLocked()
    {
        using var library = new ServedLibrary("/js/scroll-lock.js");

        var output = await library.Run(Script);

        Assert.That(output.Trim(), Is.EqualTo("[true,false]"));
    }
}
