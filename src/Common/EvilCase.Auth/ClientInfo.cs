using System.Net;

namespace EvilBrains.EvilCase.Auth;

/// <summary>
/// What a request says about its caller. None of it is a factor in accepting a token or a password; it decides
/// only which lockout counts a sign-in.
/// </summary>
public sealed record ClientInfo
{
    public string? IpAddress { get; init; }

    public string? UserAgent { get; init; }

    /// <summary>
    /// The token of the known device the browser presents, if any.
    /// </summary>
    public string? KnownDevice { get; init; }

    /// <summary>
    /// The client the lockout counts failed passwords of.
    /// </summary>
    internal string Partition => ClientPartition.ForAddress(IPAddress.TryParse(this.IpAddress, out var address) ? address : null);
}
