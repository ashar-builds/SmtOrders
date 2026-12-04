using Microsoft.AspNetCore.Mvc;
using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Common.Controllers;

/// <summary>Base class that translates handler results into HTTP responses.</summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult<T> ToOk<T>(Result<T> result) =>
        result.Match<ActionResult<T>>(
            value => StatusCode(StatusCodes.Status200OK, value),
            error => ToProblem(error));

    protected ActionResult<T> ToCreated<T>(Result<T> result, string actionName, Func<T, object> routeValues) =>
        result.Match<ActionResult<T>>(
            value => ToCreatedResponse(value, actionName, routeValues(value)),
            error => ToProblem(error));

    protected ActionResult ToNoContent(Result<Unit> result) =>
        result.Match<ActionResult>(
            _ => StatusCode(StatusCodes.Status204NoContent),
            error => ToProblem(error));

    private ObjectResult ToCreatedResponse<T>(T value, string actionName, object routeValues)
    {
        Response.Headers.Location = Url.Action(actionName, routeValues);
        return StatusCode(StatusCodes.Status201Created, value);
    }

    private ObjectResult ToProblem(ResultError error)
    {
        var (statusCode, reasons) = error switch
        {
            NotFoundError => (StatusCodes.Status404NotFound, []),
            ConflictError conflict => (StatusCodes.Status409Conflict, conflict.Reasons),
            ValidationError validation => (StatusCodes.Status400BadRequest, validation.Reasons),
            _ => (StatusCodes.Status500InternalServerError, (IReadOnlyList<string>)[]),
        };

        var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode, error.Title);
        if (reasons.Count > 0)
        {
            problem.Extensions["reasons"] = reasons;
        }

        return StatusCode(statusCode, problem);
    }
}
