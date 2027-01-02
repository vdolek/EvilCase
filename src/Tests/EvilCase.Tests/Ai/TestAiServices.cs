using EvilBrains.EvilCase.Ai;
using EvilBrains.EvilCase.Business.Ai;
using EvilBrains.EvilCase.Business.Secrets;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Data.Entities;
using EvilBrains.EvilCase.Domain.Ai;
using EvilBrains.EvilCase.Domain.Users;
using EvilBrains.EvilCase.Tests.Auth;
using EvilBrains.EvilCase.Tests.Data;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Tests.Ai;

/// <summary>
/// The AI service of a tenant over the test database; only the gateway and the clock are the test's own.
/// </summary>
internal sealed class TestAiServices(IAiGateway gateway, TimeProvider time) : IAsyncDisposable
{
    private readonly SecretCipher cipher = new(Options.Create(new SecretSettings { EncryptionKey = Convert.ToBase64String(new byte[32]) }));

    private readonly ServiceProvider ledgers = new ServiceCollection()
        .AddScoped<IUserContext>(static _ => new StubUserContext())
        .AddScoped(static provider => TestDatabase.CreateMigratedAsHost(provider.GetRequiredService<IUserContext>()))
        .AddScoped<IDbSession>(static provider => new FixedDbSession(provider.GetRequiredService<ApplicationDbContext>()))
        .AddScoped<IAiLedger>(provider => new AiLedger(provider.GetRequiredService<IDbSession>(), time))
        .BuildServiceProvider();

    /// <summary>
    /// Switches the AI on, its period from an hour ago.
    /// </summary>
    public async Task SwitchOn(TestTenant tenant, string apiKey, decimal cap, string fastModel, string strongModel)
    {
        tenant.Context.TenantAiKeys.Add(new TenantAiKey { Ciphertext = this.cipher.Encrypt(apiKey, AiKeyOwner.Of(tenant.UserContext.TenantId)) });
        tenant.Context.TenantAiSettings.Add(new TenantAiSettings
        {
            IsEnabled = true,
            Provider = AiProvider.Anthropic,
            MonthlyCap = cap,
            PeriodStart = DateTime.UtcNow.AddHours(-1),
            FastModel = fastModel,
            StrongModel = strongModel,
            TranscriptionModel = AiModelTier.Strong,
            IsScreeningEnabled = true,
            KeyHint = apiKey[^4..],
            KeySaved = DateTime.UtcNow,
        });

        await tenant.Context.SaveChangesAsync();
    }

    public async Task<IChatClient> CreateClient(TestTenant tenant, AiModelTier tier = AiModelTier.Fast)
    {
        var keys = new AiKeyReader(tenant.Session, this.cipher, tenant.UserContext, NullLogger<AiKeyReader>.Instance);
        var service = new AiService(tenant.Session, gateway, keys, tenant.UserContext, this.ledgers.GetRequiredService<IServiceScopeFactory>());

        return await service.CreateClient(AiPurpose.FileTranscription, tier, CancellationToken.None);
    }

    public async ValueTask DisposeAsync()
    {
        await this.ledgers.DisposeAsync();
    }
}
