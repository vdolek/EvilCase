using System.Text.Json;
using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Business.Ai;
using EvilBrains.EvilCase.Business.Entities;
using EvilBrains.EvilCase.Business.Files.Text;
using EvilBrains.EvilCase.Business.Secrets;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Tests.Auth;
using EvilBrains.EvilCase.Tests.Data;
using EvilBrains.EvilCase.Tests.Files.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace EvilBrains.EvilCase.Tests.Ai;

public class AiSettingsTests : TenantFixture
{
    private const string Key = "synthetic-provider-key-k3Qx";

    private static readonly DateTime Now = new(2026, 12, 29, 12, 0, 0, DateTimeKind.Utc);

    private static readonly DateTime PeriodStart = new(2026, 12, 15, 13, 30, 0, DateTimeKind.Utc);

    private readonly SecretCipher cipher = new(Options.Create(new SecretSettings { EncryptionKey = Convert.ToBase64String(new byte[32]) }));

    private IAiGateway gateway = null!;

    private AiSettingsReader reader = null!;

    private AiSettingsWriter writer = null!;

    protected override bool AsHost => true;

    [SetUp]
    public void SetUpSettings()
    {
        this.gateway = Substitute.For<IAiGateway>();
        this.gateway
            .GetOffer(Arg.Any<AiProvider>())
            .Returns(TestAiOffer.Create());

        this.reader = this.Reader(this.Tenant);
        this.writer = this.Writer(this.Tenant);
    }

    [Test]
    public async Task ATenantStartsWithTheAssistantOff()
    {
        var settings = await this.reader.ReadSettings(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(settings.IsEnabled, Is.False);
            Assert.That(settings.Key, Is.Null);
            Assert.That(settings.MonthlyCap, Is.Zero);
            Assert.That(settings.PeriodStart, Is.EqualTo(new DateTime(2026, 11, 30, 23, 0, 0, DateTimeKind.Utc)), "the period starts with the current month by Prague clocks");
            Assert.That((settings.FastModel, settings.StrongModel), Is.EqualTo((TestAiOffer.Fast, TestAiOffer.Strong)));
            Assert.That(settings.TranscriptionModel, Is.EqualTo(AiModelTier.Strong));
            Assert.That(settings.IsScreeningEnabled, Is.True);
        }
    }

    [Test]
    public async Task SavedSettingsAreReadBackFromOneRow()
    {
        await this.writer.SaveKey(new() { ApiKey = Key }, CancellationToken.None);
        await this.writer.UpdateSettings(Edit(cap: 20), CancellationToken.None);

        var outcome = await this.writer.UpdateSettings(Edit(cap: 50.005m, fastModel: TestAiOffer.Other), CancellationToken.None);

        var settings = await this.reader.ReadSettings(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(AiSettingsUpdateOutcome.Updated));
            Assert.That(settings.IsEnabled, Is.True);
            Assert.That(settings.MonthlyCap, Is.EqualTo(50.01m), "a cap is kept in whole cents");
            Assert.That(settings.PeriodStart, Is.EqualTo(PeriodStart));
            Assert.That(settings.FastModel, Is.EqualTo(TestAiOffer.Other));
            Assert.That(settings.TranscriptionModel, Is.EqualTo(AiModelTier.Fast));
            Assert.That(settings.IsScreeningEnabled, Is.False);
            Assert.That(settings.Key, Is.EqualTo(new AiKeyInfo { Hint = "k3Qx", Saved = Now }), "a save of the settings leaves the key alone");
            Assert.That(await this.Tenant.Context.TenantAiSettings.CountAsync(), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task TheAssistantIsSwitchedOnOnlyWithAKeyAndACap()
    {
        var withoutKey = await this.writer.UpdateSettings(Edit(), CancellationToken.None);

        await this.writer.SaveKey(new() { ApiKey = Key }, CancellationToken.None);
        var withoutCap = await this.writer.UpdateSettings(Edit(cap: 0.004m), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(withoutKey, Is.EqualTo(AiSettingsUpdateOutcome.KeyMissing));
            Assert.That(withoutCap, Is.EqualTo(AiSettingsUpdateOutcome.CapMissing));
        }
    }

    [Test]
    public async Task TheDatabaseHoldsThatTooWhereTheCodeDoesNot()
    {
        await this.writer.UpdateSettings(Edit(isEnabled: false), CancellationToken.None);

        var exception = await Assert.ThrowsAsync<PostgresException>(async () =>
            await this.Tenant.Context.TenantAiSettings.ExecuteUpdateAsync(static setters => setters.SetProperty(static row => row.IsEnabled, valueExpression: true)));

        Assert.That(exception!.SqlState, Is.EqualTo(PostgresErrorCodes.CheckViolation));
    }

    [Test]
    public async Task AModelWithoutAPriceIsRefused()
    {
        var fast = await this.writer.UpdateSettings(Edit(isEnabled: false, fastModel: "unknown"), CancellationToken.None);
        var strong = await this.writer.UpdateSettings(Edit(isEnabled: false, strongModel: "unknown"), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fast, Is.EqualTo(AiSettingsUpdateOutcome.UnknownFastModel));
            Assert.That(strong, Is.EqualTo(AiSettingsUpdateOutcome.UnknownStrongModel));
        }
    }

    [Test]
    public async Task ASavedKeyIsStoredEncryptedForItsTenantAndNeverReadBack()
    {
        await this.writer.SaveKey(new() { ApiKey = Key }, CancellationToken.None);

        var stored = await this.Tenant.Context.TenantAiKeys.SingleAsync();
        var response = JsonSerializer.Serialize(await this.reader.ReadSettings(CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(this.cipher.Decrypt(stored.Ciphertext, AiKeyOwner.Of(stored.TenantId)), Is.EqualTo(Key));
            Assert.That(this.cipher.Decrypt(stored.Ciphertext, AiKeyOwner.Of(Guid.CreateVersion7())), Is.Null, "the ciphertext does not open for another tenant");
            Assert.That(response, Does.Not.Contain(Key));
        }
    }

    [TestCase(AiProviderFailure.KeyRejected, AiKeySaveOutcome.Rejected)]
    [TestCase(AiProviderFailure.Unavailable, AiKeySaveOutcome.ProviderUnavailable)]
    public async Task AKeyTheProviderDidNotConfirmLeavesTheStoredOne(AiProviderFailure failure, AiKeySaveOutcome expected)
    {
        await this.writer.SaveKey(new() { ApiKey = Key }, CancellationToken.None);

        this.gateway
            .ListModels(Arg.Any<AiProvider>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns<IReadOnlyList<AiProviderModel>>(_ => throw new AiProviderException(failure, new InvalidOperationException()));

        var outcome = await this.writer.SaveKey(new() { ApiKey = "synthetic-provider-key-9999" }, CancellationToken.None);

        var settings = await this.reader.ReadSettings(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(expected));
            Assert.That(settings.Key?.Hint, Is.EqualTo("k3Qx"));
        }
    }

    [Test]
    public async Task AReplacedKeyIsGone()
    {
        await this.writer.SaveKey(new() { ApiKey = Key }, CancellationToken.None);
        await this.writer.SaveKey(new() { ApiKey = "synthetic-provider-key-9999" }, CancellationToken.None);

        var stored = await this.Tenant.Context.TenantAiKeys.SingleAsync();

        Assert.That(this.cipher.Decrypt(stored.Ciphertext, AiKeyOwner.Of(stored.TenantId)), Does.EndWith("9999"));
    }

    [Test]
    public async Task ADeletedKeySwitchesTheAssistantOff()
    {
        await this.writer.SaveKey(new() { ApiKey = Key }, CancellationToken.None);
        await this.writer.UpdateSettings(Edit(), CancellationToken.None);

        var outcome = await this.writer.DeleteKey(CancellationToken.None);
        var again = await this.writer.DeleteKey(CancellationToken.None);

        var settings = await this.reader.ReadSettings(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcome, Is.EqualTo(DeleteOutcome.Deleted));
            Assert.That(again, Is.EqualTo(DeleteOutcome.NotFound));
            Assert.That(settings.IsEnabled, Is.False);
            Assert.That(settings.Key, Is.Null);
            Assert.That(settings.MonthlyCap, Is.EqualTo(50), "the rest of the settings stays for the next key");
            Assert.That(await this.Tenant.Context.TenantAiKeys.AnyAsync(), Is.False);
        }
    }

    [Test]
    public async Task FirstWritesAtOnceAreAllStored()
    {
        await using var one = TestDatabase.CreateMigratedAsHost(this.Tenant.UserContext);
        await using var two = TestDatabase.CreateMigratedAsHost(this.Tenant.UserContext);
        await using var three = TestDatabase.CreateMigratedAsHost(this.Tenant.UserContext);

        var saved = this.Writer(this.Tenant, new TransactionalDbSession(one)).SaveKey(new() { ApiKey = Key }, CancellationToken.None);
        var updated = this.Writer(this.Tenant, new TransactionalDbSession(two)).UpdateSettings(Edit(isEnabled: false), CancellationToken.None);
        var replaced = this.Writer(this.Tenant, new TransactionalDbSession(three)).SaveKey(new() { ApiKey = Key }, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await saved, Is.EqualTo(AiKeySaveOutcome.Saved));
            Assert.That(await updated, Is.EqualTo(AiSettingsUpdateOutcome.Updated));
            Assert.That(await replaced, Is.EqualTo(AiKeySaveOutcome.Saved));
        }
    }

    [Test]
    public async Task AnotherTenantHasSettingsAndAKeyOfItsOwn()
    {
        await this.writer.SaveKey(new() { ApiKey = Key }, CancellationToken.None);
        await this.writer.UpdateSettings(Edit(), CancellationToken.None);

        await using var other = await TestTenant.Create(asHost: true);

        var before = await this.Reader(other).ReadSettings(CancellationToken.None);
        await this.Writer(other).SaveKey(new() { ApiKey = "synthetic-provider-key-9999" }, CancellationToken.None);
        await this.Writer(other).DeleteKey(CancellationToken.None);

        var own = await this.reader.ReadSettings(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(before.Key, Is.Null);
            Assert.That(before.MonthlyCap, Is.Zero);
            Assert.That(own.IsEnabled, Is.True, "a bulk write of one tenant never reaches the row of another");
            Assert.That(own.Key?.Hint, Is.EqualTo("k3Qx"));
        }
    }

    private static AiSettingsEditRequest Edit(
        bool isEnabled = true, decimal cap = 50, string fastModel = TestAiOffer.Fast, string strongModel = TestAiOffer.Strong)
    {
        return new() { IsEnabled = isEnabled, MonthlyCap = cap, PeriodStart = PeriodStart, FastModel = fastModel, StrongModel = strongModel, TranscriptionModel = AiModelTier.Fast, IsScreeningEnabled = false };
    }

    private AiSettingsReader Reader(TestTenant tenant)
    {
        return new(tenant.Session, this.gateway, new TestTimeProvider(Now));
    }

    private AiSettingsWriter Writer(TestTenant tenant, IDbSession? session = null)
    {
        var time = new TestTimeProvider(Now);
        var texts = new FileTextQueue(session ?? tenant.Session, new FileTextSignal(TestFileTextSettings.Default), tenant.UserContext, time);

        return new(session ?? tenant.Session, this.gateway, this.cipher, texts, tenant.UserContext, time);
    }
}
