using EvilBrains.EvilCase.Business.Secrets;
using EvilBrains.EvilCase.Data.DbContexts;
using EvilBrains.EvilCase.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilCase.Business.Ai;

internal sealed class AiKeyReader(IDbSession dbSession, ISecretCipher cipher, IUserContext userContext, ILogger<AiKeyReader> logger) : IAiKeyReader
{
    public async Task<string?> ReadKey(CancellationToken token)
    {
        var ciphertext = await dbSession.Current.TenantAiKeys
            .Select(static key => key.Ciphertext)
            .SingleOrDefaultAsync(token);

        if (ciphertext is null)
            return null;

        var apiKey = cipher.Decrypt(ciphertext, AiKeyOwner.Of(userContext.TenantId));

        if (apiKey is null)
            logger.LogWarning("The stored AI key does not open with the encryption key of the deployment; it has to be entered again");

        return apiKey;
    }
}
