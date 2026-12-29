using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Tests.Hosting;

public class SecretSettingsValidationTests
{
    [TestCase("")]
    [TestCase("c2hvcnQ=")]
    public void AMissingOrInvalidEncryptionKeyStopsTheStart(string encryptionKey)
    {
        using var host = new EvilCaseHost(encryptionKey: encryptionKey);

        var exception = Assert.Throws<OptionsValidationException>(() => host.CreateClient());

        Assert.That(exception?.Message, Does.Contain("EvilBrains:EvilCase:Secrets:EncryptionKey"), "the message names the setting to fix");
    }
}
