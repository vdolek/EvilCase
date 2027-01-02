using EvilBrains.EvilCase.Api.Contract.Files;
using EvilBrains.EvilCase.Business.Files.Text;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

[ApiController]
[GenerateApiClient]
[Route("api/files/missing-text")]
public class MissingFileTextsController : ControllerBase
{
    [HttpGet("")]
    public async Task<MissingFileTextListResponse> ListMissingFileTexts(
        [FromServices] IFileTextReader texts, [FromQuery] MissingFileTextListRequest request, CancellationToken token)
    {
        return await texts.ListMissingFileTexts(request, token);
    }
}
