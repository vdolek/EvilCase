using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Tests.Auth;

/// <summary>
/// The sign-in against the stored failures and known devices. Each test signs in with an e-mail of its own.
/// </summary>
public class LoginLockoutTests
{
    private const string Wrong = "not-the-password";

    private const int MaxFailedAttemptsPerEmail = 8;

    private static readonly ClientInfo Client = new() { IpAddress = "192.0.2.1" };

    private static readonly ClientInfo OtherClient = new() { IpAddress = "198.51.100.7" };

    private readonly AuthSettings settings = CreateSettings();

    private TestTimeProvider time = null!;

    private string email = null!;

    [SetUp]
    public async Task SeedTheUser()
    {
        this.time = new(new DateTime(2026, 8, 1, 12, 0, 0, DateTimeKind.Utc));
        this.email = $"{Guid.CreateVersion7():N}@evilcase.test";

        await using var context = TestDatabase.CreateMigrated();

        await TestUsers.Add(context, this.email, AuthTestHarness.PasswordHash);
    }

    [Test]
    public async Task TheFifthWrongPasswordLocksTheClientOutUntilTheLockoutEnds()
    {
        var failures = await this.Fail(5, static _ => Client);
        var whileLocked = await this.Login(AuthTestHarness.Password, Client);
        var otherClient = await this.Login(AuthTestHarness.Password, OtherClient);

        this.time.Advance(this.settings.Lockout.Duration);
        var afterwards = await this.Login(AuthTestHarness.Password, Client);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(failures[..^1].Select(static result => result.Value), Is.All.EqualTo(LoginFailure.InvalidCredentials));
            Assert.That(failures[^1].Value, Is.EqualTo(LoginFailure.LockedOut), "the fifth failure locks the client out");
            Assert.That(whileLocked.Value, Is.EqualTo(LoginFailure.LockedOut), "the right password does not open a lockout");
            Assert.That(otherClient.Value, Is.TypeOf<AuthSession>(), "the lockout holds only for the client that failed");
            Assert.That(afterwards.Value, Is.TypeOf<AuthSession>());
        }
    }

    [Test]
    public async Task AnUnknownEmailIsLockedOutLikeAKnownOne()
    {
        this.email = $"{Guid.CreateVersion7():N}@evilcase.test";

        var failures = await this.Fail(5, static _ => Client);

        Assert.That(failures[^1].Value, Is.EqualTo(LoginFailure.LockedOut), "the lockout does not tell a user's e-mail from an unknown one");
    }

    [Test]
    public async Task OfTwoParallelAttemptsAtTheLastOneOnlyOneGetsToVerify()
    {
        await using var first = TestDatabase.CreateMigrated();
        await using var second = TestDatabase.CreateMigrated();

        for (var attempt = 1; attempt < 5; attempt++)
            await this.Lockout(first).CountLoginAttempt(this.email, "client", knownDeviceId: null, CancellationToken.None);

        var attempts = await Task.WhenAll(
            this.Lockout(first).CountLoginAttempt(this.email, "client", knownDeviceId: null, CancellationToken.None),
            this.Lockout(second).CountLoginAttempt(this.email, "client", knownDeviceId: null, CancellationToken.None));

        Assert.That(attempts.Count(static attempt => attempt is not null), Is.EqualTo(1), "the database counts the attempts, so parallel guesses cannot outrun the lockout");
    }

    [Test]
    public async Task FailuresFromManyClientsLockTheEmailForEveryClient()
    {
        await this.Fail(MaxFailedAttemptsPerEmail, Numbered);
        var fresh = await this.Login(AuthTestHarness.Password, Numbered(200));

        this.time.Advance(this.settings.Lockout.EmailDuration);
        var afterwards = await this.Login(AuthTestHarness.Password, Numbered(200));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fresh.Value, Is.EqualTo(LoginFailure.LockedOut), "the ceiling per e-mail holds across clients");
            Assert.That(afterwards.Value, Is.TypeOf<AuthSession>());
        }
    }

    [Test]
    public async Task AKnownDeviceSignsInPastTheCeilingButNotPastItsClientsLockout()
    {
        var device = await this.SignIn(Client);
        await this.Fail(MaxFailedAttemptsPerEmail, Numbered);

        var stranger = await this.Login(AuthTestHarness.Password, Numbered(200));
        var renewed = await this.SignIn(Client with { KnownDevice = device });
        var replaced = await this.Login(AuthTestHarness.Password, Numbered(201) with { KnownDevice = device });
        await this.Fail(5, _ => Client with { KnownDevice = renewed });
        var lockedClient = await this.Login(AuthTestHarness.Password, Client with { KnownDevice = renewed });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(stranger.Value, Is.EqualTo(LoginFailure.LockedOut), "the ceiling holds for a browser without the device");
            Assert.That(renewed, Is.Not.EqualTo(device), "a sign-in replaces the device it presented");
            Assert.That(replaced.Value, Is.EqualTo(LoginFailure.LockedOut), "a replaced device no longer skips the ceiling");
            Assert.That(lockedClient.Value, Is.EqualTo(LoginFailure.LockedOut), "a known device stays under its client's lockout");
        }
    }

    [Test]
    public async Task AKnownDeviceIsLockedOutFromEveryAddress()
    {
        var device = await this.SignIn(Client);
        await this.Fail(5, client => Numbered(client) with { KnownDevice = device });

        var fresh = await this.Login(AuthTestHarness.Password, Numbered(100) with { KnownDevice = device });
        var without = await this.Login(AuthTestHarness.Password, Numbered(101));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fresh.Value, Is.EqualTo(LoginFailure.LockedOut), "a leaked device cookie guesses no faster from many addresses");
            Assert.That(without.Value, Is.TypeOf<AuthSession>(), "the device's lockout leaves other browsers alone");
        }
    }

    [Test]
    public async Task AnAttemptTheDevicesLockoutRefusesDoesNotCountForItsClient()
    {
        var device = await this.SignIn(Client);
        await this.Fail(5, client => Numbered(client) with { KnownDevice = device });
        await this.Fail(5, _ => Client with { KnownDevice = device });

        var neighbour = await this.Login(AuthTestHarness.Password, Client);

        Assert.That(neighbour.Value, Is.TypeOf<AuthSession>(), "attempts a locked device makes do not lock the other browsers of its address");
    }

    [Test]
    public async Task AnExpiredDeviceNoLongerSkipsTheCeiling()
    {
        var device = await this.SignIn(Client);
        this.time.Advance(TimeSpan.FromDays(365));
        await this.Fail(MaxFailedAttemptsPerEmail, Numbered);

        var expired = await this.Login(AuthTestHarness.Password, Numbered(100) with { KnownDevice = device });

        Assert.That(expired.Value, Is.EqualTo(LoginFailure.LockedOut));
    }

    [Test]
    public async Task OnlyTheNewestTenDevicesStayKnown()
    {
        var first = await this.SignIn(Client);

        for (var signIn = 0; signIn < 10; signIn++)
            await this.SignIn(Client);

        await this.Fail(MaxFailedAttemptsPerEmail, Numbered);

        var oldest = await this.Login(AuthTestHarness.Password, Numbered(100) with { KnownDevice = first });

        Assert.That(oldest.Value, Is.EqualTo(LoginFailure.LockedOut), "the eleventh sign-in forgets the oldest device");
    }

    [Test]
    public async Task AttemptsOfALockedOutClientDoNotCountTowardsTheCeiling()
    {
        await this.Fail(2 * MaxFailedAttemptsPerEmail, static _ => Client);

        var other = await this.Login(AuthTestHarness.Password, OtherClient);

        Assert.That(other.Value, Is.TypeOf<AuthSession>());
    }

    [Test]
    public async Task ASignInAtTheCeilingNeitherCountsNorLocks()
    {
        await this.Fail(MaxFailedAttemptsPerEmail - 1, Numbered);

        var atTheCeiling = await this.Login(AuthTestHarness.Password, Numbered(100));
        var next = await this.Login(AuthTestHarness.Password, Numbered(101));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(atTheCeiling.Value, Is.TypeOf<AuthSession>());
            Assert.That(next.Value, Is.TypeOf<AuthSession>(), "a sign-in that reaches the ceiling takes back the lock it set");
        }
    }

    [Test]
    public async Task AnAttemptTheCeilingRefusesDoesNotCountForItsClient()
    {
        await this.Fail(MaxFailedAttemptsPerEmail, Numbered);
        this.time.Advance(TimeSpan.FromMinutes(50));
        await this.Fail(5, static _ => Client);

        this.time.Advance(TimeSpan.FromMinutes(10));
        var afterwards = await this.Login(AuthTestHarness.Password, Client);

        Assert.That(afterwards.Value, Is.TypeOf<AuthSession>());
    }

    [Test]
    public async Task TheCeilingCountsTheHourFromItsFirstFailure()
    {
        await this.Fail(4, Numbered);
        this.time.Advance(TimeSpan.FromMinutes(40));
        await this.Fail(3, static client => Numbered(client + 4));
        this.time.Advance(TimeSpan.FromMinutes(40));
        await this.Fail(3, static client => Numbered(client + 7));

        var fresh = await this.Login(AuthTestHarness.Password, Numbered(200));

        Assert.That(fresh.Value, Is.TypeOf<AuthSession>());
    }

    [Test]
    public async Task ASignInLeavesNoWindowOfTheCeilingBehind()
    {
        await this.SignIn(Client);
        this.time.Advance(TimeSpan.FromMinutes(30));
        await this.Fail(4, Numbered);
        this.time.Advance(TimeSpan.FromMinutes(31));
        var failures = await this.Fail(4, static client => Numbered(client + 4));

        Assert.That(failures[^1].Value, Is.EqualTo(LoginFailure.LockedOut), "the window starts at the first failure after a sign-in, as for an unknown e-mail");
    }

    [Test]
    public async Task ASignInForgetsTheClientsFailures()
    {
        await this.Fail(4, static _ => Client);
        await this.SignIn(Client);

        var next = await this.Login(Wrong, Client);

        Assert.That(next.Value, Is.EqualTo(LoginFailure.InvalidCredentials));
    }

    [Test]
    public async Task FailuresOlderThanALockoutAreForgotten()
    {
        await this.Fail(4, static _ => Client);
        this.time.Advance(this.settings.Lockout.Duration + TimeSpan.FromSeconds(1));

        var next = await this.Login(Wrong, Client);

        Assert.That(next.Value, Is.EqualTo(LoginFailure.InvalidCredentials));
    }

    [Test]
    public async Task TheFailuresKeepNoEmailInPlainText()
    {
        await this.Login(Wrong, Client);

        await using var context = TestDatabase.CreateMigrated();
        var stored = await context.LoginFailures.Select(static failure => failure.EmailHash).ToListAsync();

        Assert.That(stored, Has.None.Contains("@"), "what was typed into the e-mail field is not stored in plain text");
    }

    private static AuthSettings CreateSettings()
    {
        var shipped = AuthTestHarness.CreateSettings();

        return shipped with { Lockout = shipped.Lockout with { MaxFailedAttemptsPerEmail = MaxFailedAttemptsPerEmail } };
    }

    private static ClientInfo Numbered(int client)
    {
        return new() { IpAddress = string.Create(CultureInfo.InvariantCulture, $"203.0.113.{client + 1}") };
    }

    private LoginLockout Lockout(ApplicationDbContext context)
    {
        return new(new FixedDbSession(context), Options.Create(this.settings), this.time, NullLogger<LoginLockout>.Instance);
    }

    private async Task<LoginResult> Login(string password, ClientInfo client)
    {
        await using var context = TestDatabase.CreateMigrated();
        var session = new FixedDbSession(context);

        var service = new AuthService(
            session,
            new UserStore(session),
            new RefreshTokenStore(session),
            new KnownDeviceStore(session),
            this.Lockout(context),
            new AuthTokenService(Options.Create(this.settings), this.time),
            AuthTestHarness.PasswordHasher,
            Options.Create(this.settings),
            this.time,
            NullLogger<AuthService>.Instance);

        return await service.Login(this.email, password, client, CancellationToken.None);
    }

    private async Task<string> SignIn(ClientInfo client)
    {
        var result = await this.Login(AuthTestHarness.Password, client);

        return UnionAssert.Holds<AuthSession>(result).KnownDevice!;
    }

    private async Task<LoginResult[]> Fail(int count, Func<int, ClientInfo> client)
    {
        var results = new LoginResult[count];

        for (var attempt = 0; attempt < count; attempt++)
            results[attempt] = await this.Login(Wrong, client(attempt));

        return results;
    }
}
