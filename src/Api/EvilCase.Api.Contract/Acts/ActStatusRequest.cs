using EvilBrains.EvilCase.Domain.Acts;

namespace EvilBrains.EvilCase.Api.Contract.Acts;

public sealed record ActStatusRequest
{
    /// <summary>
    /// Null takes the status off; Sent also sets the act's date to today's Prague date.
    /// </summary>
    public ActStatus? Status { get; init; }
}
