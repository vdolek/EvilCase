using EvilBrains.EvilCase.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Tests.Auth;

public class AuthServiceTests
{
    private const string WrongPassword = "not-the-password";

    private AuthTestHarness harness = null!;

    [SetUp]
    public void SetUp()
    {
        this.harness = new();
    }

    [Test]
    public async Task SigningInReturnsBothTokensAndTheUsersRole()
    {
        var session = UnionAssert.Holds<AuthSession>(await this.harness.Login(AuthTestHarness.Password));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.AccessToken, Is.Not.Empty);
            Assert.That(session.RefreshToken, Is.Not.Empty);
            Assert.That(session.Email, Is.EqualTo(AuthTestHarness.Email));
            Assert.That(session.Role, Is.EqualTo(this.harness.User.Role));
            Assert.That(this.harness.RefreshTokens.All, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task SigningInRehashesAPasswordStoredInAnOlderFormat()
    {
        var older = new PasswordHasher<object>(Options.Create(new PasswordHasherOptions { CompatibilityMode = PasswordHasherCompatibilityMode.IdentityV2 }));
        var stored = older.HashPassword(null!, AuthTestHarness.Password);
        await this.harness.Users.SetPasswordHash(this.harness.User.Id, stored, CancellationToken.None);

        await this.harness.SignIn();

        var rehashed = this.harness.Users.GetUser(this.harness.User.Id).PasswordHash;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rehashed, Is.Not.EqualTo(stored));
            Assert.That(
                AuthTestHarness.PasswordHasher.VerifyHashedPassword(null!, rehashed, AuthTestHarness.Password),
                Is.EqualTo(PasswordVerificationResult.Success));
        }
    }

    [Test]
    public async Task TheRefreshTokenIsNeverStoredAsGiven()
    {
        var session = await this.harness.SignIn();

        Assert.That(
            this.harness.RefreshTokens.All.Select(static token => token.TokenHash),
            Has.No.Member(session.RefreshToken));
    }

    [Test]
    public async Task TheEmailIsMatchedRegardlessOfCaseAndSurroundingSpace()
    {
        var result = await this.harness.Service.Login(
            "  USER@EvilCase.TEST ",
            AuthTestHarness.Password,
            new(),
            CancellationToken.None);

        Assert.That(result.Value, Is.TypeOf<AuthSession>());
    }

    [Test]
    public async Task AnUnknownEmailIsRejectedTheSameWayAWrongPasswordIs()
    {
        var unknown = await this.harness.Service.Login(
            "nobody@evilcase.test",
            AuthTestHarness.Password,
            new(),
            CancellationToken.None);

        var wrong = await this.harness.Login(WrongPassword);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(unknown.Value, Is.EqualTo(LoginFailure.InvalidCredentials));
            Assert.That(wrong.Value, Is.EqualTo(LoginFailure.InvalidCredentials));
        }
    }
}
