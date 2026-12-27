using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Tests.Auth;

internal sealed class AuthTestHarness
{
    public const string Email = "user@evilcase.test";

    public const string Password = "correct-horse-battery-staple";

    public const int MaxFailedAttempts = 5;

    public static readonly Guid Tenant = Guid.CreateVersion7();

    public static readonly IPasswordHasher<User> PasswordHasher = new PasswordHasher<User>();

    /// <summary>
    /// Hashed once: the hash is deliberately slow and every test would otherwise pay for it again.
    /// </summary>
    public static readonly string PasswordHash = PasswordHasher.HashPassword(null!, Password);

    private static readonly DateTime Start = new(2026, 8, 1, 12, 0, 0, DateTimeKind.Utc);

    public AuthTestHarness()
    {
        this.Time = new(Start);
        this.RefreshTokens = new FakeRefreshTokenStore(this.Time);
        this.Settings = CreateSettings();

        this.User = this.Users.SeedUser(
            new()
            {
                TenantId = Tenant,
                Email = Email,
                PasswordHash = PasswordHash,
                Role = UserRole.Admin,
            });

        this.Service = new AuthService(
            Substitute.For<IDbSession>(),
            this.Users,
            this.RefreshTokens,
            new FakeKnownDeviceStore(),
            new FakeLoginLockout(),
            new AuthTokenService(Options.Create(this.Settings), this.Time),
            PasswordHasher,
            Options.Create(this.Settings),
            this.Time,
            NullLogger<AuthService>.Instance);
    }

    public FakeUserStore Users { get; } = new();

    public FakeRefreshTokenStore RefreshTokens { get; }

    public TestTimeProvider Time { get; }

    public AuthSettings Settings { get; }

    public User User { get; }

    public IAuthService Service { get; }

    public static AuthSettings CreateSettings()
    {
        return new()
        {
            Jwt = new()
            {
                Issuer = "https://auth.evilcase.test",
                Audience = "EvilCase",
                AccessTokenExpiration = TimeSpan.FromMinutes(15),
                Key = new string('k', 64),
            },
            RefreshToken = new()
            {
                Expiration = TimeSpan.FromDays(14),
                SessionExpiration = TimeSpan.FromDays(30),
            },
            Lockout = new()
            {
                MaxFailedAttempts = MaxFailedAttempts,
                Duration = TimeSpan.FromMinutes(15),
                MaxFailedAttemptsPerEmail = 100,
                EmailDuration = TimeSpan.FromHours(1),
            },
        };
    }

    public async Task<AuthSession> SignIn()
    {
        var result = await this.Service.Login(Email, Password, new(), CancellationToken.None);

        return result is AuthSession session ? session : throw new InvalidOperationException("The harness could not sign in");
    }

    public async Task<LoginResult> Login(string password)
    {
        return await this.Service.Login(Email, password, new(), CancellationToken.None);
    }

    public async Task<AuthSession?> Refresh(string refreshToken)
    {
        return await this.RefreshOutcome(refreshToken) is AuthSession session ? session : null;
    }

    public async Task<RefreshResult> RefreshOutcome(string refreshToken)
    {
        return await this.Service.Refresh(refreshToken, new(), CancellationToken.None);
    }
}
