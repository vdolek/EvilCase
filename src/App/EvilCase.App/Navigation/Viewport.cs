using Microsoft.JSInterop;

namespace EvilBrains.EvilCase.App.Navigation;

internal sealed class Viewport(IJSRuntime jsRuntime) : JsModule(jsRuntime, "./js/ec-viewport.js"), IViewport
{
    public async Task<bool> IsMobile()
    {
        return await this.Invoke<bool>("isMobile");
    }
}
