using System.Diagnostics;
using EvilBrains.EvilCase.Api.Contract.Ai;
using EvilBrains.EvilCase.Api.Problems;
using EvilBrains.EvilCase.Auth;
using EvilBrains.EvilCase.Business.Ai;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

/// <summary>
/// The tenant's AI settings and spend: every user reads them, an administrator changes them, an API token never reaches here
/// (SDD-006).
/// </summary>
[ApiController]
[GenerateApiClient]
[Route(AiRoute.Template)]
public class AiController : ControllerBase
{
    [HttpGet("settings")]
    public async Task<AiSettingsResponse> GetAiSettings([FromServices] IAiSettingsReader reader, CancellationToken token)
    {
        return await reader.ReadSettings(token);
    }

    [HttpPut("settings")]
    [Authorize(AdminPolicy.Name)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> EditAiSettings(
        [FromServices] IAiSettingsWriter writer, [FromBody] AiSettingsEditRequest request, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.UpdateSettings(request, token)));
    }

    [HttpPut("key")]
    [Authorize(AdminPolicy.Name)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult> SaveAiKey([FromServices] IAiSettingsWriter writer, [FromBody] AiKeyEditRequest request, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.SaveKey(request, token)));
    }

    [HttpDelete("key")]
    [Authorize(AdminPolicy.Name)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> DeleteAiKey([FromServices] IAiSettingsWriter writer, CancellationToken token)
    {
        return this.Answer(OutcomeProblems.Of(await writer.DeleteKey(token), AiProblems.KeyMissing));
    }

    [HttpGet("usage")]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<AiUsageResponse> GetAiUsage([FromServices] IAiUsageReader reader, [FromQuery] AiUsageRequest request, CancellationToken token)
    {
        return await reader.ReadUsage(request, token);
    }

    [HttpPost("test")]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<AiConnectionTestResponse>> TestAiConnection([FromServices] IAiConnectionTester tester, CancellationToken token)
    {
        var result = await tester.TestConnection(token);

        return result switch
        {
            AiConnectionTestResponse response => response,
            AiConnectionTestFailure failure => this.Problem(OutcomeProblems.Of(failure)),
            _ => throw new UnreachableException(),
        };
    }
}
