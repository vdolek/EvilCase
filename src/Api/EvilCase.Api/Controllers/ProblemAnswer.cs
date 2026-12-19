using EvilBrains.EvilCase.Api.Problems;
using Microsoft.AspNetCore.Mvc;

namespace EvilBrains.EvilCase.Api.Controllers;

internal static class ProblemAnswer
{
    public static ActionResult Problem(this ControllerBase controller, ApiProblem problem)
    {
        if (problem.Field is null)
            return controller.Problem(detail: problem.Detail, statusCode: problem.Status, title: problem.Title);

        controller.ModelState.AddModelError(problem.Field, problem.Detail!);

        return controller.ValidationProblem(statusCode: problem.Status);
    }

    /// <summary>
    /// No content where the outcome carries no problem.
    /// </summary>
    public static ActionResult Answer(this ControllerBase controller, ApiProblem? problem)
    {
        return problem is null ? controller.NoContent() : controller.Problem(problem);
    }
}
