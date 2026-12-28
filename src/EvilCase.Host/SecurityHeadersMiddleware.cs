using EvilBrains.EvilCase.Api.Contract.Files;

namespace EvilBrains.EvilCase.Host;

internal sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    /// <summary>
    /// Nothing is allowed but what a directive names. Blazor WebAssembly compiles its runtime, which is what
    /// 'wasm-unsafe-eval' allows; the app carries no inline script. <c>EcTable</c> passes its column template
    /// on the style attribute. The file preview shows a converted picture and an attachment of a data message
    /// as <c>blob:</c> URLs and reads a PDF with a same-origin module worker.
    /// </summary>
    private const string ContentSecurityPolicy =
        "default-src 'none'; "
            + "script-src 'self' 'wasm-unsafe-eval'; "
            + "style-src 'self' 'unsafe-inline'; "
            + "img-src 'self' blob:; "
            + "media-src 'self' blob:; "
            + "font-src 'self'; "
            + "connect-src 'self'; "
            + "manifest-src 'self'; "
            + "worker-src 'self'; "
            + "base-uri 'self'; "
            + "form-action 'self'; "
            + "frame-ancestors 'none'";

    private const string PermissionsPolicy =
        "accelerometer=(), camera=(), display-capture=(), geolocation=(), gyroscope=(), hid=(), idle-detection=(), "
            + "local-fonts=(), magnetometer=(), microphone=(), midi=(), payment=(), screen-wake-lock=(), serial=(), "
            + "usb=(), xr-spatial-tracking=()";

    /// <summary>
    /// Sandboxed, so a file served inline never runs script on the app's origin.
    /// </summary>
    private const string FileContentSecurityPolicy = "sandbox; frame-ancestors 'none'";

    private static readonly Func<object, Task> WriteHeaders = static async state =>
    {
        var response = (HttpResponse)state;
        var headers = response.Headers;

        headers.ContentSecurityPolicy = IsFileContent(response.HttpContext.Request.Path) ? FileContentSecurityPolicy : ContentSecurityPolicy;
        headers.XContentTypeOptions = "nosniff";
        headers.XFrameOptions = "DENY";
        headers["X-Robots-Tag"] = "noindex, nofollow";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Cross-Origin-Opener-Policy"] = "same-origin";
        headers["Cross-Origin-Resource-Policy"] = "same-origin";
        headers["Permissions-Policy"] = PermissionsPolicy;
    };

    public async Task Invoke(HttpContext context)
    {
        // Written when the response starts rather than here: the exception handler clears the response
        // before it writes the problem details, which would drop headers set on the way in.
        context.Response.OnStarting(WriteHeaders, context.Response);

        await next(context);
    }

    // Routing ignores a trailing slash, so the match does too.
    private static bool IsFileContent(PathString path)
    {
        return path.StartsWithSegments(FileLinkRoute.Path, StringComparison.OrdinalIgnoreCase)
            || (path.StartsWithSegments("/api/files", StringComparison.OrdinalIgnoreCase)
                && path.Value!.TrimEnd('/').EndsWith("/content", StringComparison.OrdinalIgnoreCase));
    }
}
