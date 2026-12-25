using EvilBrains.ApiClient;
using EvilBrains.EvilCase.Api.Contract.Logging;
using EvilBrains.Logging.AspNetCore;
using EvilBrains.Logging.Contract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

[ApiController]
[GenerateApiClient]
[AllowAnonymous]
[Route(ClientLogRoute.Template)]
public class LogsController : ControllerBase
{
    // Kestrel would otherwise accept 30 MB before model validation gets to reject the batch.
    private const int MaxRequestBodyBytes = 4 * 1024 * 1024;

    [HttpPost("")]
    [RequestSizeLimit(MaxRequestBodyBytes)]
    public async Task WriteClientLogs([FromServices] IClientLogWriter writer, [FromBody] ClientLogBatch batch)
    {
        await writer.Write(batch, this.HttpContext);
    }
}
