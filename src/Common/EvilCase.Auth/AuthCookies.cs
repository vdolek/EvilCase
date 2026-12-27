using Microsoft.AspNetCore.Http;

namespace EvilBrains.EvilCase.Auth;

/// <summary>
/// The sign-in cookies. The <c>__Host-</c> prefix is a promise the browser enforces: secure, path <c>/</c> and
/// no domain, so no sibling subdomain can plant a cookie this host would then accept as its own.
/// </summary>
public static class AuthCookies
{
    internal const string RefreshName = "__Host-evilcase-refresh";

    internal const string AccessName = "__Host-evilcase-access";

    /// <summary>
    /// Outlives a sign-out: it says the browser signed in before, not that it is signed in.
    /// </summary>
    internal const string KnownDeviceName = "__Host-evilcase-device";

    // The prefix only holds for this exact path, so it is not a free choice.
    private const string Path = "/";

    public static string? ReadRefreshToken(HttpRequest request)
    {
        return Read(request, RefreshName);
    }

    internal static string? ReadAccessToken(HttpRequest request)
    {
        return Read(request, AccessName);
    }

    public static string? ReadKnownDevice(HttpRequest request)
    {
        return Read(request, KnownDeviceName);
    }

    public static void Write(HttpResponse response, AuthSession session, TimeProvider timeProvider)
    {
        response.Cookies.Append(RefreshName, session.RefreshToken, Options(session.RefreshTokenExpires));

        // Max-Age, not Expires: a browser whose clock runs ahead would drop the short-lived cookie on arrival.
        var accessOptions = Options(expires: null);
        accessOptions.MaxAge = session.AccessTokenExpires - timeProvider.GetUtcNow().UtcDateTime;

        response.Cookies.Append(AccessName, session.AccessToken, accessOptions);

        if (session is { KnownDevice: { } device, KnownDeviceExpires: { } deviceExpires })
        {
            var deviceOptions = Options(expires: null);
            deviceOptions.MaxAge = deviceExpires - timeProvider.GetUtcNow().UtcDateTime;

            response.Cookies.Append(KnownDeviceName, device, deviceOptions);
        }
    }

    public static void Clear(HttpResponse response)
    {
        response.Cookies.Delete(RefreshName, Options(expires: null));
        response.Cookies.Delete(AccessName, Options(expires: null));
    }

    /// <summary>
    /// Reads a cookie by its exact name. <c>Request.Cookies</c> ignores case, so a sibling subdomain could plant
    /// <c>__HOST-…</c>, which a browser does not hold to the prefix, and have it read as the real one.
    /// </summary>
    private static string? Read(HttpRequest request, string name)
    {
        if (!Microsoft.Net.Http.Headers.CookieHeaderValue.TryParseList(request.Headers.Cookie, out var cookies))
            return null;

        // A host-only cookie exists once per name; a second one was planted, and neither is trusted.
        var matches = cookies
            .Where(cookie => cookie.Name.Equals(name, StringComparison.Ordinal))
            .Take(2)
            .ToList();

        return matches is [{ Value.Length: > 0 } only] ? only.Value.ToString() : null;
    }

    // Delete has to repeat these: a browser only drops a cookie whose attributes match.
    private static CookieOptions Options(DateTime? expires)
    {
        return new()
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = Path,
            Expires = expires,
        };
    }
}
