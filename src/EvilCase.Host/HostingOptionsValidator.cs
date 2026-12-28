using System.Net;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilCase.Host;

internal sealed class HostingOptionsValidator(IConfiguration configuration) : IValidateOptions<HostingOptions>
{
    private const string KnownProxyNetworksKey = HostingOptions.Section + ":" + nameof(HostingOptions.KnownProxyNetworks);

    public ValidateOptionsResult Validate(string? name, HostingOptions options)
    {
        // A single value binds to no list, which would trust every address.
        if (!string.IsNullOrEmpty(configuration[KnownProxyNetworksKey]))
            return ValidateOptionsResult.Fail($"{KnownProxyNetworksKey} is a list: set its entries as KnownProxyNetworks__0, KnownProxyNetworks__1 and so on.");

        // With both lists empty the middleware trusts every address.
        if (options.BehindReverseProxy && options.KnownProxyNetworks.Count == 0)
            return ValidateOptionsResult.Fail($"{KnownProxyNetworksKey} needs the proxy's address range while BehindReverseProxy is on, such as KnownProxyNetworks__0=10.244.0.0/16.");

        var invalid = options.KnownProxyNetworks
            .Where(static network => !IPNetwork.TryParse(network, out _))
            .ToList();

        return invalid.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"{KnownProxyNetworksKey} holds entries that are not CIDR ranges: {string.Join(", ", invalid)}.");
    }
}
