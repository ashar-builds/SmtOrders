using SmtOrders.Contracts.Common;
using SmtOrders.Client.Common.Api;
using System.Net;
using SmtOrders.Client.Common.Results;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Tests.Support;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Tests.Features;

[TestClass]
public sealed class ComponentHandlerTests(TestContext testContext) : HandlerTestBase(testContext)
{
    [TestMethod]
    public async Task Get_Succeeds_ReturnsTheItemsWithoutWarnings()
    {
        var entityId = Guid.CreateVersion7();
        Server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List(Json.Component(entityId, "Resistor", 5)));

        var result = await Handler<GetComponentsHandler>().HandleAsync(new ListRequest(1, 5), null, CancellationToken);

        var items = Success(result).Items;
        Assert.HasCount(1, items);
        Assert.AreEqual(entityId, items[0].Id);
        Assert.IsEmpty(Warnings);
    }

    [TestMethod]
    public async Task Get_WhenTheServerFails_ReturnsAnUnexpectedErrorAndLogsAWarning()
    {
        Server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.InternalServerError);

        var result = await Handler<GetComponentsHandler>().HandleAsync(new ListRequest(1, 5), null, CancellationToken);

        Failure<PagedResponse<ComponentResponse>, UnexpectedError>(result);
        var warning = Assert.ContainsSingle(Warnings);
        Assert.Contains("Loading the components", warning.Message);
        Assert.Contains("UnexpectedError", warning.Message);
    }

    [TestMethod]
    public async Task Get_WhenTheServerIsUnreachable_ReturnsAnUnavailableError()
    {
        Server.Fail(HttpMethod.Get, "/api/components", new HttpRequestException("down"));

        var result = await Handler<GetComponentsHandler>().HandleAsync(new ListRequest(1, 5), null, CancellationToken);

        Failure<PagedResponse<ComponentResponse>, UnavailableError>(result);
    }

    [TestMethod]
    public async Task Create_PostsTheCamelCaseBodyAndReturnsTheNewId()
    {
        var newId = Guid.CreateVersion7();
        Server.Respond(HttpMethod.Post, "/api/components", HttpStatusCode.Created, Json.Id(newId));

        var result = await Handler<CreateComponentHandler>().HandleAsync(new CreateComponentRequest { Description = "Resistor", Quantity = 5 }, CancellationToken);

        Assert.AreEqual(newId, Success(result).Id);
        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Post, "/api/components"));
        Assert.AreEqual($"{{\"description\":\"Resistor\",\"quantity\":5}}", request.Body);
        Assert.IsEmpty(Warnings);
    }

    [TestMethod]
    public async Task Create_WhenTheServerRejectsTheFields_ReturnsFieldErrorsAndLogsAWarning()
    {
        Server.Problem(HttpMethod.Post, "/api/components", HttpStatusCode.BadRequest, "One or more validation errors occurred.", Json.Errors("Description", "The Description field is required."));

        var result = await Handler<CreateComponentHandler>().HandleAsync(new CreateComponentRequest { Description = "Resistor", Quantity = 5 }, CancellationToken);

        var error = Failure<SmtOrders.Contracts.Common.IdResponse, FieldValidationError>(result);
        CollectionAssert.AreEqual(new[] { "The Description field is required." }, error.Errors["Description"]);
        Assert.ContainsSingle(Warnings);
    }

    [TestMethod]
    public async Task Update_PutsToTheItemRouteWithTheBody()
    {
        var entityId = Guid.CreateVersion7();
        Server.Respond(HttpMethod.Put, $"/api/components/{entityId}", HttpStatusCode.OK, Json.Id(entityId));

        var result = await Handler<UpdateComponentHandler>().HandleAsync(entityId, new UpdateComponentRequest { Description = "Resistor 22k", Quantity = 7 }, CancellationToken);

        Assert.AreEqual(entityId, Success(result).Id);
        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Put, $"/api/components/{entityId}"));
        Assert.AreEqual($"{{\"description\":\"Resistor 22k\",\"quantity\":7}}", request.Body);
    }

    [TestMethod]
    public async Task Update_WhenTheItemIsGone_ReturnsNotFoundAndLogsAWarning()
    {
        var entityId = Guid.CreateVersion7();
        Server.Problem(HttpMethod.Put, $"/api/components/{entityId}", HttpStatusCode.NotFound, "It was not found.");

        var result = await Handler<UpdateComponentHandler>().HandleAsync(entityId, new UpdateComponentRequest { Description = "Resistor 22k", Quantity = 7 }, CancellationToken);

        Assert.AreEqual("It was not found.", Failure<SmtOrders.Contracts.Common.IdResponse, NotFoundError>(result).Title);
        Assert.Contains("Updating a component", Assert.ContainsSingle(Warnings).Message);
    }

    [TestMethod]
    public async Task Delete_SendsADeleteToTheItemRoute()
    {
        var entityId = Guid.CreateVersion7();
        Server.Respond(HttpMethod.Delete, $"/api/components/{entityId}", HttpStatusCode.NoContent);

        var result = await Handler<DeleteComponentHandler>().HandleAsync(entityId, CancellationToken);

        Assert.AreEqual(Unit.Value, Success(result));
        Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Delete, $"/api/components/{entityId}"));
        Assert.IsEmpty(Warnings);
    }

    [TestMethod]
    public async Task Delete_WhenTheItemIsInUse_ReturnsTheConflictReasonsAndLogsAWarning()
    {
        var entityId = Guid.CreateVersion7();
        Server.Problem(HttpMethod.Delete, $"/api/components/{entityId}", HttpStatusCode.Conflict, "It is in use.", Json.Reasons("Used by A."));

        var result = await Handler<DeleteComponentHandler>().HandleAsync(entityId, CancellationToken);

        var error = Failure<Unit, ConflictError>(result);
        CollectionAssert.AreEqual(new[] { "Used by A." }, error.Reasons.ToArray());
        Assert.Contains("Deleting a component", Assert.ContainsSingle(Warnings).Message);
    }

    [TestMethod]
    public async Task Delete_WhenCancelled_ThrowsOperationCanceled()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => Handler<DeleteComponentHandler>().HandleAsync(Guid.CreateVersion7(), cancelled.Token));
        Assert.IsEmpty(Server.Requests);
    }
}
