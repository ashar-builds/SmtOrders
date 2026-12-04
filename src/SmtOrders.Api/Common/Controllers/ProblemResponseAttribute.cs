using Microsoft.AspNetCore.Mvc;

namespace SmtOrders.Api.Common.Controllers;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class ProblemResponseAttribute(int statusCode)
    : ProducesResponseTypeAttribute(typeof(ProblemDetails), statusCode, ProblemContentType)
{
    public const string ProblemContentType = "application/problem+json";
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class ValidationProblemResponseAttribute()
    : ProducesResponseTypeAttribute(
        typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest,
        ProblemResponseAttribute.ProblemContentType);

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class NoContentResponseAttribute()
    : ProducesResponseTypeAttribute(typeof(void), StatusCodes.Status204NoContent);
