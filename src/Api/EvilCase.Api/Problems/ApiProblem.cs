using Microsoft.AspNetCore.Http;

namespace EvilBrains.EvilCase.Api.Problems;

/// <summary>
/// A refusal as a REST endpoint and its MCP tool both answer it (SDD-023). Field makes it a validation error on that field.
/// </summary>
internal sealed record ApiProblem(int Status, string Title, string? Detail = null, string? Field = null)
{
    public const string ValidationTitle = "One or more validation errors occurred.";

    public static ApiProblem NotFound(string title)
    {
        return new ApiProblem(StatusCodes.Status404NotFound, title);
    }

    public static ApiProblem Conflict(string title, string detail)
    {
        return new ApiProblem(StatusCodes.Status409Conflict, title, detail);
    }

    public static ApiProblem Invalid(string field, string detail)
    {
        return new ApiProblem(StatusCodes.Status400BadRequest, ValidationTitle, detail, field);
    }
}
