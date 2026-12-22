using EvilBrains.ApiClient;
using EvilBrains.EvilCase.Api.Contract.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;

namespace EvilBrains.EvilCase.Api.Controllers;

[ApiController]
[GenerateApiClient]
[Route("api/environment")]
public class EnvironmentController : ControllerBase
{
    [HttpGet("")]
    public EnvironmentInfo GetEnvironment([FromServices] IHostEnvironment environment)
    {
        return new EnvironmentInfo { Name = environment.EnvironmentName, IsProduction = environment.IsProduction() };
    }
}
