namespace EvilBrains.EvilCase.App.Navigation;

internal interface IViewport
{
    /// <summary>
    /// The window is narrower than the <c>lg</c> breakpoint now.
    /// </summary>
    public Task<bool> IsMobile();
}
