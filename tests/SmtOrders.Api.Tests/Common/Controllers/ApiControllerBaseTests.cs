using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using NSubstitute;
using SmtOrders.Api.Common.Controllers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Common.Controllers;

[TestClass]
public sealed class ApiControllerBaseTests
{
    private readonly ProbeController controller = ControllerTestSetup.Prepare(new ProbeController());

    [TestMethod]
    public void ToOk_WithValue_ReturnsStatus200WithValue()
    {
        var actionResult = controller.OkFrom(Value(7));

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual(7, ControllerTestSetup.ValueOf<int>(actionResult.Result));
    }

    [TestMethod]
    public void ToOk_WithNotFound_ReturnsProblem404WithoutReasons()
    {
        var actionResult = controller.OkFrom(Failure(new NotFoundError("Order was not found.")));

        var problem = AssertProblem(actionResult.Result, StatusCodes.Status404NotFound, "Order was not found.");
        Assert.IsFalse(problem.Extensions.ContainsKey("reasons"));
    }

    [TestMethod]
    public void ToOk_WithConflict_ReturnsProblem409WithReasons()
    {
        var error = new ConflictError("Order cannot be deleted.", ["It contains 2 boards."]);

        var actionResult = controller.OkFrom(Failure(error));

        var problem = AssertProblem(actionResult.Result, StatusCodes.Status409Conflict, "Order cannot be deleted.");
        CollectionAssert.AreEqual(error.Reasons.ToList(), ((IReadOnlyList<string>)problem.Extensions["reasons"]!).ToList());
    }

    [TestMethod]
    public void ToOk_WithValidationError_ReturnsProblem400WithReasons()
    {
        var error = new ValidationError("The request is invalid.", ["Quantity must be at least 1."]);

        var actionResult = controller.OkFrom(Failure(error));

        var problem = AssertProblem(actionResult.Result, StatusCodes.Status400BadRequest, "The request is invalid.");
        Assert.IsTrue(problem.Extensions.ContainsKey("reasons"));
    }

    [TestMethod]
    public void ToOk_WithUnmappedErrorType_ReturnsProblem500()
    {
        var actionResult = controller.OkFrom(Failure(new UnmappedError("Something else went wrong.")));

        var problem = AssertProblem(actionResult.Result, StatusCodes.Status500InternalServerError, "Something else went wrong.");
        Assert.IsFalse(problem.Extensions.ContainsKey("reasons"));
    }

    [TestMethod]
    public void ToCreated_WithValue_ReturnsStatus201WithValueAndLocationHeader()
    {
        var id = Guid.CreateVersion7();

        var actionResult = controller.CreatedFrom(Value(id));

        Assert.AreEqual(StatusCodes.Status201Created, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual(id, ControllerTestSetup.ValueOf<Guid>(actionResult.Result));
        Assert.AreEqual(ControllerTestSetup.LocationUrl, controller.Response.Headers.Location.ToString());
        controller.Url.Received(1).Action(Arg.Is<UrlActionContext>(context =>
            context.Action == "GetById" && Equals(context.Values!.GetType().GetProperty("id")!.GetValue(context.Values), id)));
    }

    [TestMethod]
    public void ToCreated_WithNotFound_ReturnsProblem404WithoutLocationHeader()
    {
        var actionResult = controller.CreatedFrom(Failure<Guid>(new NotFoundError("Order was not found.")));

        AssertProblem(actionResult.Result, StatusCodes.Status404NotFound, "Order was not found.");
        Assert.IsFalse(controller.Response.Headers.ContainsKey("Location"));
    }

    [TestMethod]
    public void ToNoContent_WithUnit_ReturnsStatus204()
    {
        var actionResult = controller.NoContentFrom(Unit.Value);

        Assert.AreEqual(StatusCodes.Status204NoContent, ControllerTestSetup.StatusOf(actionResult));
    }

    [TestMethod]
    public void ToNoContent_WithConflict_ReturnsProblem409()
    {
        var actionResult = controller.NoContentFrom(new ConflictError("Blocked.", ["Has children."]));

        AssertProblem(actionResult, StatusCodes.Status409Conflict, "Blocked.");
    }

    private static ProblemDetails AssertProblem(IActionResult? actionResult, int expectedStatus, string expectedTitle)
    {
        Assert.AreEqual(expectedStatus, ControllerTestSetup.StatusOf(actionResult));
        var problem = ControllerTestSetup.ValueOf<ProblemDetails>(actionResult);
        Assert.AreEqual(expectedStatus, problem.Status);
        Assert.AreEqual(expectedTitle, problem.Title);
        return problem;
    }

    private static Result<int> Value(int value) => value;

    private static Result<Guid> Value(Guid value) => value;

    private static Result<int> Failure(ResultError error) => error;

    private static Result<T> Failure<T>(ResultError error) => error;

    private sealed record UnmappedError(string Title) : ResultError(Title);

    private sealed class ProbeController : ApiControllerBase
    {
        public ActionResult<int> OkFrom(Result<int> result) => ToOk(result);

        public ActionResult<Guid> CreatedFrom(Result<Guid> result) =>
            ToCreated(result, "GetById", id => new { id });

        public ActionResult NoContentFrom(Result<Unit> result) => ToNoContent(result);
    }
}
