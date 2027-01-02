using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Business.Ai;
using EvilBrains.EvilCase.Business.Secrets;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Tests.Ai;

public class AiConnectionTesterTests : TenantFixture
{
    private const string Key = "synthetic-provider-key";

    private static readonly DateTime Retirement = new(2027, 6, 30, 0, 0, 0, DateTimeKind.Utc);

    private readonly IAiGateway gateway = Substitute.For<IAiGateway>();

    protected override bool AsHost => true;

    [Test]
    public async Task TheTestTellsWhichModelsTheKeyReaches()
    {
        await this.SaveKey(Cipher(keyByte: 1));
        this.gateway
            .ListModels(AiProvider.Anthropic, Key, Arg.Any<CancellationToken>())
            .Returns([new AiProviderModel { Id = TestAiOffer.Strong, RetiresAt = Retirement }, new AiProviderModel { Id = TestAiOffer.Other, RetiresAt = null }]);

        var result = await this.Test(Cipher(keyByte: 1));

        Assert.That(
            result.Value,
            Is.EqualTo(new AiConnectionTestResponse
            {
                FastModel = new() { IsAvailable = false },
                StrongModel = new() { IsAvailable = true, RetiresAt = Retirement },
            }));
    }

    [TestCase(AiProviderFailure.KeyRejected, AiConnectionTestFailure.KeyRejected)]
    [TestCase(AiProviderFailure.Unavailable, AiConnectionTestFailure.ProviderUnavailable)]
    [TestCase(AiProviderFailure.RequestRejected, AiConnectionTestFailure.ProviderUnavailable)]
    public async Task AFailureOfTheProviderIsAResult(AiProviderFailure failure, AiConnectionTestFailure expected)
    {
        await this.SaveKey(Cipher(keyByte: 1));
        this.gateway
            .ListModels(Arg.Any<AiProvider>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<AiProviderModel>>(_ => throw new AiProviderException(failure, new InvalidOperationException()));

        var result = await this.Test(Cipher(keyByte: 1));

        Assert.That(result.Value, Is.EqualTo(expected));
    }

    [Test]
    public async Task AKeyThatDoesNotOpenCountsAsMissing()
    {
        var withoutKey = await this.Test(Cipher(keyByte: 1));

        await this.SaveKey(Cipher(keyByte: 1));
        var afterTheDeploymentKeyChanged = await this.Test(Cipher(keyByte: 2));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutKey.Value, Is.EqualTo(AiConnectionTestFailure.KeyMissing));
            Assert.That(afterTheDeploymentKeyChanged.Value, Is.EqualTo(AiConnectionTestFailure.KeyMissing));
        }
    }

    private static SecretCipher Cipher(byte keyByte)
    {
        return new(Options.Create(new SecretSettings { EncryptionKey = Convert.ToBase64String([.. Enumerable.Repeat(keyByte, 32)]) }));
    }

    private async Task<AiConnectionTestResult> Test(SecretCipher cipher)
    {
        var keys = new AiKeyReader(this.Tenant.Session, cipher, this.Tenant.UserContext, NullLogger<AiKeyReader>.Instance);

        return await new AiConnectionTester(this.Tenant.Session, this.gateway, keys).TestConnection(CancellationToken.None);
    }

    private async Task SaveKey(SecretCipher cipher)
    {
        this.Tenant.Context.TenantAiKeys.Add(new TenantAiKey { Ciphertext = cipher.Encrypt(Key, AiKeyOwner.Of(this.Tenant.UserContext.TenantId)) });
        this.Tenant.Context.TenantAiSettings.Add(new TenantAiSettings
        {
            IsEnabled = false,
            Provider = AiProvider.Anthropic,
            MonthlyCap = 0,
            PeriodStart = DateTime.UtcNow,
            FastModel = TestAiOffer.Fast,
            StrongModel = TestAiOffer.Strong,
            TranscriptionModel = AiModelTier.Strong,
            IsScreeningEnabled = true,
        });

        await this.Tenant.Context.SaveChangesAsync();
    }
}
