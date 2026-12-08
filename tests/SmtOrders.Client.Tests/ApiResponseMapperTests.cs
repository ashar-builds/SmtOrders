using SmtOrders.Contracts.Common;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using SmtOrders.Client.Common.Results;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Tests.Support;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Tests;

[TestClass]
public sealed class ApiResponseMapperTests(TestContext testContext) : IDisposable
{
    private readonly FakeApiServer server = new();

    private ServiceProvider? provider;

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose()
    {
        provider?.Dispose();
        server.Dispose();
    }

    private IComponentsApi Api()
    {
        provider ??= new ServiceCollection().AddClientUnderTest(server).BuildServiceProvider();
        return provider.GetRequiredService<IComponentsApi>();
    }

    [TestMethod]
    public async Task Success_WithContent_ReturnsTheContent()
    {
        var id = Guid.CreateVersion7();
        server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List(Json.Component(id, "Resistor", 5)));

        var result = await ApiCall.Of(Api().GetComponentsAsync(1, 20, null, null, null, null, CancellationToken));

        var components = Success(result).Items;
        Assert.HasCount(1, components);
        Assert.AreEqual(new ComponentResponse(id, "Resistor", 5), components[0]);
    }

    [TestMethod]
    public async Task Success_WithAnEmptyBodyWhereContentIsExpected_IsUnexpected()
    {
        server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK);

        var result = await ApiCall.Of(Api().GetComponentsAsync(1, 20, null, null, null, null, CancellationToken));

        Assert.IsInstanceOfType<UnexpectedError>(Failure(result));
    }

    [TestMethod]
    public async Task Success_WithAMalformedBody_IsUnexpected()
    {
        server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, "{ not json");

        var result = await ApiCall.Of(Api().GetComponentsAsync(1, 20, null, null, null, null, CancellationToken));

        Assert.IsInstanceOfType<UnexpectedError>(Failure(result));
    }

    [TestMethod]
    public async Task NoContent_MapsToUnit()
    {
        var id = Guid.CreateVersion7();
        server.Respond(HttpMethod.Delete, $"/api/components/{id}", HttpStatusCode.NoContent);

        var result = await ApiCall.Of(Api().DeleteComponentAsync(id, CancellationToken));

        Assert.AreEqual(Unit.Value, result.Match(unit => unit, _ => throw new AssertFailedException("expected success")));
    }

    [TestMethod]
    public async Task BadRequest_WithFieldErrors_MapsToFieldValidationError()
    {
        server.Problem(HttpMethod.Post, "/api/components", HttpStatusCode.BadRequest, "One or more validation errors occurred.", Json.Errors("Quantity", "must be at least 1"));

        var result = await ApiCall.Of(Api().CreateComponentAsync(new CreateComponentRequest { Description = "x", Quantity = 0 }, CancellationToken));

        var error = Assert.IsInstanceOfType<FieldValidationError>(Failure(result));
        Assert.AreEqual("One or more validation errors occurred.", error.Title);
        CollectionAssert.AreEqual(new[] { "must be at least 1" }, error.Errors["Quantity"]);
    }

    [TestMethod]
    public async Task BadRequest_WithReasonsOnly_MapsToValidationErrorWithTheReasons()
    {
        server.Problem(HttpMethod.Post, "/api/components", HttpStatusCode.BadRequest, "The input is invalid.", Json.Reasons("The request is required."));

        var result = await ApiCall.Of(Api().CreateComponentAsync(new CreateComponentRequest { Description = "x", Quantity = 1 }, CancellationToken));

        var error = Assert.IsInstanceOfType<ValidationError>(Failure(result));
        CollectionAssert.AreEqual(new[] { "The request is required." }, error.Reasons.ToArray());
    }

    [TestMethod]
    public async Task BadRequest_WithoutABody_MapsToValidationErrorWithADefaultTitle()
    {
        server.Respond(HttpMethod.Post, "/api/components", HttpStatusCode.BadRequest);

        var result = await ApiCall.Of(Api().CreateComponentAsync(new CreateComponentRequest { Description = "x", Quantity = 1 }, CancellationToken));

        var error = Assert.IsInstanceOfType<ValidationError>(Failure(result));
        Assert.AreEqual("The request was rejected.", error.Title);
        Assert.IsEmpty(error.Reasons);
    }

    [TestMethod]
    public async Task NotFound_MapsToNotFoundErrorWithTheServerTitle()
    {
        var id = Guid.CreateVersion7();
        server.Problem(HttpMethod.Delete, $"/api/components/{id}", HttpStatusCode.NotFound, $"Component {id} was not found.");

        var result = await ApiCall.Of(Api().DeleteComponentAsync(id, CancellationToken));

        var error = Assert.IsInstanceOfType<NotFoundError>(Failure(result));
        Assert.AreEqual($"Component {id} was not found.", error.Title);
    }

    [TestMethod]
    public async Task Conflict_MapsToConflictErrorWithTheReasons()
    {
        var id = Guid.CreateVersion7();
        server.Problem(HttpMethod.Delete, $"/api/components/{id}", HttpStatusCode.Conflict, "The component is in use.", Json.Reasons("Board A uses this component.", "Board B uses this component."));

        var result = await ApiCall.Of(Api().DeleteComponentAsync(id, CancellationToken));

        var error = Assert.IsInstanceOfType<ConflictError>(Failure(result));
        Assert.AreEqual("The component is in use.", error.Title);
        Assert.HasCount(2, error.Reasons);
    }

    [TestMethod]
    public async Task Conflict_WithANonJsonBody_StillMapsToConflictErrorWithADefaultTitle()
    {
        var id = Guid.CreateVersion7();
        server.Respond(HttpMethod.Delete, $"/api/components/{id}", HttpStatusCode.Conflict, "<html>conflict</html>", "text/html");

        var result = await ApiCall.Of(Api().DeleteComponentAsync(id, CancellationToken));

        var error = Assert.IsInstanceOfType<ConflictError>(Failure(result));
        Assert.AreEqual("The request conflicts with the current data.", error.Title);
        Assert.IsEmpty(error.Reasons);
    }

    [TestMethod]
    [DataRow(HttpStatusCode.InternalServerError)]
    [DataRow(HttpStatusCode.BadGateway)]
    [DataRow(HttpStatusCode.MethodNotAllowed)]
    public async Task OtherStatuses_MapToUnexpectedErrorWithoutLeakingTheBody(HttpStatusCode status)
    {
        server.Respond(HttpMethod.Get, "/api/components", status, "secret stack trace", "text/plain");

        var result = await ApiCall.Of(Api().GetComponentsAsync(1, 20, null, null, null, null, CancellationToken));

        var error = Assert.IsInstanceOfType<UnexpectedError>(Failure(result));
        Assert.DoesNotContain("secret", error.Title);
    }

    [TestMethod]
    public async Task TransportFailure_MapsToUnavailableError()
    {
        server.Fail(HttpMethod.Get, "/api/components", new HttpRequestException("connection refused"));

        var result = await ApiCall.Of(Api().GetComponentsAsync(1, 20, null, null, null, null, CancellationToken));

        var error = Assert.IsInstanceOfType<UnavailableError>(Failure(result));
        Assert.Contains("cannot be reached", error.Title);
    }

    private static PagedResponse<ComponentResponse> Success(Result<PagedResponse<ComponentResponse>> result) =>
        result.Match(components => components, error => throw new AssertFailedException($"expected success but got {error}"));

    private static ResultError Failure<T>(Result<T> result) =>
        result.Match<ResultError>(_ => throw new AssertFailedException("expected a failure"), error => error);
}
