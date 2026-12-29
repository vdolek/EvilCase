using EvilBrains.EvilCase.App.Navigation;

namespace EvilBrains.EvilCase.Tests.Frontend;

/// <summary>
/// A desktop window until a test narrows it.
/// </summary>
internal sealed class StubViewport : IViewport
{
    public bool Mobile { get; set; }

    public Task<bool> IsMobile()
    {
        return Task.FromResult(this.Mobile);
    }
}
