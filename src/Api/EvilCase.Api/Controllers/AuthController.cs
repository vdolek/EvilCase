using System.Diagnostics;
using System.Security.Claims;
using EvilBrains.EvilCase.Api.Contract.User;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Domain.Enums;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

[ApiController]
[GenerateApiClient]
[Route(AuthRoute.Template)]
public class AuthController : ControllerBase
{
    // Mirrors RefreshToken.UserAgent's MaxLength.
    private const int UserAgentMaxLength = 256;

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status423Locked)]
    public async Task<ActionResult<LoginResponse>> Login(
        [FromServices] IAuthService authService,
        [FromServices] TimeProvider timeProvider,
        [FromBody] LoginRequest request,
        CancellationToken token)
    {
        var result = await authService.Login(request.Email, request.Password, this.DescribeClient(), token);

        if (result is not AuthSession session)
        {
            // A separate status for the lockout, so the page can say why without parsing a message.
            return result is LoginFailure.LockedOut
                ? this.Problem(statusCode: StatusCodes.Status423Locked, title: "Account temporarily locked")
                : this.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid credentials");
        }

        // The browser's previous session, if any, ends with the cookie this response replaces.
        if (AuthCookies.ReadRefreshToken(this.Request) is { Length: > 0 } previous)
            await authService.SignOut(previous, token);

        AuthCookies.Write(this.Response, session, timeProvider);

        return this.Ok(Describe(session));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoginResponse>> Refresh([FromServices] IAuthService authService, [FromServices] TimeProvider timeProvider, CancellationToken token)
    {
        var refreshToken = AuthCookies.ReadRefreshToken(this.Request);

        var result = refreshToken is { Length: > 0 }
            ? await authService.Refresh(refreshToken, this.DescribeClient(), token)
            : RefreshFailure.Rejected;

        if (result is not AuthSession session)
        {
            // The cookie already holds, or is about to hold, another tab's replacement; the caller retries.
            if (result is RefreshFailure.Raced)
                return this.Problem(statusCode: StatusCodes.Status409Conflict, title: "Refresh superseded");

            AuthCookies.Clear(this.Response);

            return this.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid refresh token");
        }

        AuthCookies.Write(this.Response, session, timeProvider);

        return this.Ok(Describe(session));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> Logout([FromServices] IAuthService authService, CancellationToken token)
    {
        // Anonymous on purpose: an expired access token must not stop someone from signing out, and the
        // cookie is the only thing this needs.
        var refreshToken = AuthCookies.ReadRefreshToken(this.Request);

        if (refreshToken is { Length: > 0 })
            await authService.SignOut(refreshToken, token);

        AuthCookies.Clear(this.Response);

        return this.NoContent();
    }

    [HttpPost("logout-everywhere")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult> LogoutEverywhere([FromServices] IAuthService authService, [FromServices] IUserContext userContext, CancellationToken token)
    {
        await authService.SignOutEverywhere(userContext.UserId, token);

        AuthCookies.Clear(this.Response);

        return this.NoContent();
    }

    [HttpPut("password")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ChangePassword(
        [FromServices] IAuthService authService,
        [FromServices] IUserContext userContext,
        [FromBody] ChangePasswordRequest request,
        CancellationToken token)
    {
        // From the authenticated access token: the refresh cookie could name another session.
        var keptAuthSessionId = Guid.TryParse(this.User.FindFirstValue(AuthClaims.AuthSessionId), out var authSessionId)
            ? authSessionId
            : (Guid?)null;

        var outcome = await authService.ChangePassword(
            userContext.UserId,
            request.CurrentPassword,
            request.NewPassword,
            keptAuthSessionId,
            token);

        return outcome switch
        {
            PasswordChangeOutcome.Changed => this.NoContent(),
            PasswordChangeOutcome.WrongPassword => this.Problem(ApiProblem.Invalid(nameof(ChangePasswordRequest.CurrentPassword), UserProblems.WrongPasswordDetail)),
            _ => throw new UnreachableException(),
        };
    }

    [HttpGet("me")]
    [Authorize]
    public UserInfo UserInfo()
    {
        var email = this.User.Identity?.Name
            ?? throw new InvalidOperationException("Authenticated user is missing the name claim");

        return new() { Email = email, Role = this.Role() };
    }

    private static LoginResponse Describe(AuthSession session)
    {
        return new()
        {
            ExpiresAt = session.AccessTokenExpires,
            Email = session.Email,
            Role = session.Role,
        };
    }

    private UserRole Role()
    {
        return EnumName.ParseOrDefault<UserRole>(this.User.FindFirstValue(AuthClaims.Role)) ?? UserRole.User;
    }

    private ClientInfo DescribeClient()
    {
        var userAgent = this.Request.Headers.UserAgent.ToString();

        return new()
        {
            IpAddress = this.HttpContext.Connection.RemoteIpAddress?.ToString(),
            KnownDevice = AuthCookies.ReadKnownDevice(this.Request),
            UserAgent = userAgent.Length switch
            {
                0 => null,
                <= UserAgentMaxLength => userAgent,
                _ => userAgent[..UserAgentMaxLength],
            },
        };
    }
}
