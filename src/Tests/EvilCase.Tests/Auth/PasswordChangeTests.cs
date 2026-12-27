using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Users;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Tests.Auth;

public class PasswordChangeTests : TenantFixture
{
    private const string NewPassword = "a-new-long-password";

    // Long enough for an unblocked statement to finish many times over.
    private static readonly TimeSpan Blocked = TimeSpan.FromSeconds(1);

    private Guid colleagueId;

    private AuthService service = null!;

    [SetUp]
    public async Task SetUpUsers()
    {
        this.colleagueId = Guid.CreateVersion7();
        var tenantId = this.Tenant.UserContext.TenantId;

        this.Tenant.Context.Users.Add(new()
        {
            Id = this.colleagueId,
            TenantId = tenantId,
            Email = $"{this.colleagueId}@example.com",
            PasswordHash = AuthTestHarness.PasswordHash,
            Role = UserRole.User,
        });
        await this.Tenant.Context.SaveChangesAsync();

        await this.Tenant.Context.Users
            .Where(user => user.Id == this.Tenant.UserId)
            .ExecuteUpdateAsync(static setters => setters.SetProperty(static user => user.PasswordHash, AuthTestHarness.PasswordHash));

        // The update above goes past the tracker, which still holds the seeded row.
        this.Tenant.Context.ChangeTracker.Clear();

        var session = new TransactionalDbSession(this.Tenant.Context);
        var settings = Options.Create(AuthTestHarness.CreateSettings());

        this.service = new AuthService(
            session,
            new UserStore(session),
            new RefreshTokenStore(session),
            new KnownDeviceStore(session),
            new LoginLockout(session, settings, TimeProvider.System, NullLogger<LoginLockout>.Instance),
            new AuthTokenService(settings, TimeProvider.System),
            AuthTestHarness.PasswordHasher,
            settings,
            TimeProvider.System,
            NullLogger<AuthService>.Instance);
    }

    [Test]
    public async Task AWrongCurrentPasswordChangesNothing()
    {
        var other = await this.AddSession(this.Tenant.UserId);

        var outcome = await this.Change("wrong-password", keptAuthSessionId: null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(PasswordChangeOutcome.WrongPassword));
            Assert.That(await this.PasswordIs(AuthTestHarness.Password), Is.True, "a refused change keeps the password");
            Assert.That(await this.IsLive(other), Is.True, "a refused change ends no session");
        }
    }

    [Test]
    public async Task AChangeKeepsOnlyTheNamedSession()
    {
        var kept = await this.AddSession(this.Tenant.UserId);
        var other = await this.AddSession(this.Tenant.UserId);
        var colleagues = await this.AddSession(this.colleagueId);

        var outcome = await this.Change(AuthTestHarness.Password, kept.AuthSessionId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(PasswordChangeOutcome.Changed));
            Assert.That(await this.PasswordIs(NewPassword), Is.True);
            Assert.That(await this.IsLive(kept), Is.True, "the device that changes the password stays signed in");
            Assert.That(await this.IsLive(other), Is.False, "every other session ends");
            Assert.That(await this.IsLive(colleagues), Is.True, "another user's session is left alone");
        }
    }

    [Test]
    public async Task WithoutASessionOfItsOwnAChangeEndsEverySession()
    {
        var own = await this.AddSession(this.Tenant.UserId);
        var colleagues = await this.AddSession(this.colleagueId);

        await this.Change(AuthTestHarness.Password, colleagues.AuthSessionId);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.IsLive(own), Is.False, "another user's session id keeps no session");
            Assert.That(await this.IsLive(colleagues), Is.True);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ARevocationWaitsForARotationInFlight(bool changingPassword)
    {
        await using var rotating = TestDatabase.CreateMigrated(this.Tenant.UserContext);
        await using var rotation = await rotating.Database.BeginTransactionAsync();
        await new RefreshTokenStore(new TransactionalDbSession(rotating)).LockUser(this.Tenant.UserId, CancellationToken.None);
        var replacement = this.NewSession(this.Tenant.UserId);
        rotating.RefreshTokens.Add(replacement);
        await rotating.SaveChangesAsync();

        var revocation = changingPassword
            ? this.Change(AuthTestHarness.Password, keptAuthSessionId: null)
            : this.service.SignOutEverywhere(this.Tenant.UserId, CancellationToken.None);
        await Task.Delay(Blocked);
        var ranAhead = revocation.IsCompleted;

        await rotation.CommitAsync();
        await revocation;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ranAhead, Is.False, "a revocation waits for the rotation ahead of it");
            Assert.That(await this.IsLive(replacement), Is.False, "the replacement of that rotation is revoked too");
        }
    }

    [Test]
    public async Task ARotationWaitsForARevocationInFlight()
    {
        var spent = await this.AddSession(this.Tenant.UserId);

        await using var revoking = TestDatabase.CreateMigrated(this.Tenant.UserContext);
        await using var revocation = await revoking.Database.BeginTransactionAsync();
        await new RefreshTokenStore(new TransactionalDbSession(revoking)).LockUser(this.Tenant.UserId, CancellationToken.None);

        var store = new RefreshTokenStore(new TransactionalDbSession(this.Tenant.Context));
        var rotation = store.RotateRefreshToken(spent.Id, this.NewSession(this.Tenant.UserId), DateTime.UtcNow, CancellationToken.None);
        await Task.Delay(Blocked);
        var ranAhead = rotation.IsCompleted;

        await revocation.CommitAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(ranAhead, Is.False, "a rotation waits for the revocation ahead of it");
            Assert.That(await rotation, Is.True);
        }
    }

    [Test]
    public async Task AWrongCurrentPasswordCountsTowardNoLockout()
    {
        for (var attempt = 0; attempt <= AuthTestHarness.MaxFailedAttempts; attempt++)
            await this.Change("wrong-password", keptAuthSessionId: null);

        var email = await this.Tenant.Context.Users
            .Where(user => user.Id == this.Tenant.UserId)
            .Select(static user => user.Email)
            .SingleAsync();

        var result = await this.service.Login(email, AuthTestHarness.Password, new(), CancellationToken.None);

        Assert.That(UnionAssert.Holds<AuthSession>(result), Is.Not.Null, "only a sign-in counts toward the lockout");
    }

    private async Task<PasswordChangeOutcome> Change(string currentPassword, Guid? keptAuthSessionId)
    {
        return await this.service.ChangePassword(this.Tenant.UserId, currentPassword, NewPassword, keptAuthSessionId, CancellationToken.None);
    }

    private RefreshToken NewSession(Guid userId)
    {
        return new()
        {
            UserId = userId,
            AuthSessionId = Guid.CreateVersion7(),
            TokenHash = RefreshTokenValue.Hash(RefreshTokenValue.Create()),
            Expires = DateTime.UtcNow.AddDays(30),
            SessionExpires = DateTime.UtcNow.AddDays(90),
        };
    }

    private async Task<RefreshToken> AddSession(Guid userId)
    {
        var session = this.NewSession(userId);

        this.Tenant.Context.RefreshTokens.Add(session);
        await this.Tenant.Context.SaveChangesAsync();

        return session;
    }

    private async Task<bool> IsLive(RefreshToken session)
    {
        return await this.Tenant.Context.RefreshTokens
            .AsNoTracking()
            .AnyAsync(token => token.Id == session.Id && token.RevokedAt == null);
    }

    private async Task<bool> PasswordIs(string password)
    {
        var user = await this.Tenant.Context.Users
            .AsNoTracking()
            .SingleAsync(user => user.Id == this.Tenant.UserId);

        return AuthTestHarness.PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
    }
}
