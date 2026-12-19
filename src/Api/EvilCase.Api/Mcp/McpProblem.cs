using System.ComponentModel.DataAnnotations;
using EvilBrains.EvilCase.Api.Problems;
using ModelContextProtocol;

namespace EvilBrains.EvilCase.Api.Mcp;

/// <summary>
/// A tool answers a refusal as a tool error carrying the Problem Details title and detail its REST endpoint answers with.
/// </summary>
internal static class McpProblem
{
    public const string ValidationTitle = "One or more validation errors occurred.";

    public static McpException Of(string title, string? detail = null)
    {
        return new McpException(detail is null ? title : $"{title}: {detail}");
    }

    public static McpException Of(ApiProblem problem)
    {
        return Of(problem.Title, problem.Field is null ? problem.Detail : $"{problem.Field}: {problem.Detail}");
    }

    /// <summary>
    /// The answer where the outcome carries no problem.
    /// </summary>
    public static string Answer(ApiProblem? problem, string answer)
    {
        return problem is null ? answer : throw Of(problem);
    }

    /// <summary>
    /// The data annotations REST model validation checks on the same DTO.
    /// </summary>
    public static void Validate(object request)
    {
        var results = new List<ValidationResult>();

        if (Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true))
            return;

        var errors = results.Select(static result => $"{string.Join(", ", result.MemberNames)}: {result.ErrorMessage}");

        throw Of(ValidationTitle, string.Join(' ', errors));
    }
}
