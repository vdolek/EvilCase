using EvilBrains.EvilCase.Business;
using EvilBrains.EvilCase.Business.Files.Signatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EvilBrains.EvilCase.Tests.Architecture;

public class ServiceInterfaceTests
{
    [Test]
    public void EveryBusinessServiceIsResolvedThroughAnInterface()
    {
        var services = new ServiceCollection().AddEvilCaseBusiness();

        var concrete = services
            .Where(static service => service.ServiceType.Assembly == typeof(Bootstrap).Assembly)
            .Where(static service => !service.ServiceType.IsInterface)
            .Where(static service => !typeof(IHostedService).IsAssignableFrom(service.ServiceType))

            // Loaded certificates, not a service.
            .Where(static service => service.ServiceType != typeof(SignatureTrust))
            .Select(static service => service.ServiceType.Name)
            .ToList();

        Assert.That(concrete, Is.Empty, "a class resolved from DI is consumed through an interface");
    }
}
