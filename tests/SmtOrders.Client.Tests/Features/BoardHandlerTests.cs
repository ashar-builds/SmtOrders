using SmtOrders.Contracts.Common;
using SmtOrders.Client.Common.Api;
using System.Net;
using SmtOrders.Client.Common.Results;
using SmtOrders.Client.Features.Boards;
using SmtOrders.Client.Tests.Support;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Tests.Features;

[TestClass]
public sealed class BoardHandlerTests(TestContext testContext) : HandlerTestBase(testContext)
{
    [TestMethod]
    public async Task Get_Succeeds_ReturnsTheItemsWithoutWarnings()
    {
        var entityId = Guid.CreateVersion7();
        var componentId = Guid.CreateVersion7();
        Server.Respond(HttpMethod.Get, "/api/boards", HttpStatusCode.OK, Json.List(Json.Board(entityId, "Main", 120.5m, 80m, Json.Component(componentId, "Resistor", 5))));

        var result = await Handler<GetBoardsHandler>().HandleAsync(new ListRequest(1, 5), null, null, CancellationToken);

        var items = Success(result).Items;
        Assert.HasCount(1, items);
        Assert.AreEqual(entityId, items[0].Id);
        Assert.IsEmpty(Warnings);
    }

    [TestMethod]
    public async Task Get_WhenTheServerFails_ReturnsAnUnexpectedErrorAndLogsAWarning()
    {
        Server.Respond(HttpMethod.Get, "/api/boards", HttpStatusCode.InternalServerError);

        var result = await Handler<GetBoardsHandler>().HandleAsync(new ListRequest(1, 5), null, null, CancellationToken);

        Failure<PagedResponse<BoardResponse>, UnexpectedError>(result);
        var warning = Assert.ContainsSingle(Warnings);
        Assert.Contains("Loading the boards", warning.Message);
        Assert.Contains("UnexpectedError", warning.Message);
    }

    [TestMethod]
    public async Task Get_WhenTheServerIsUnreachable_ReturnsAnUnavailableError()
    {
        Server.Fail(HttpMethod.Get, "/api/boards", new HttpRequestException("down"));

        var result = await Handler<GetBoardsHandler>().HandleAsync(new ListRequest(1, 5), null, null, CancellationToken);

        Failure<PagedResponse<BoardResponse>, UnavailableError>(result);
    }

    [TestMethod]
    public async Task Create_PostsTheCamelCaseBodyAndReturnsTheNewId()
    {
        var newId = Guid.CreateVersion7();
        var componentId = Guid.CreateVersion7();
        Server.Respond(HttpMethod.Post, "/api/boards", HttpStatusCode.Created, Json.Id(newId));

        var result = await Handler<CreateBoardHandler>().HandleAsync(new CreateBoardRequest { Description = "Main", Length = 120.5m, Width = 80m, ComponentIds = [componentId] }, CancellationToken);

        Assert.AreEqual(newId, Success(result).Id);
        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Post, "/api/boards"));
        Assert.AreEqual($"{{\"description\":\"Main\",\"length\":120.5,\"width\":80,\"componentIds\":[\"{componentId}\"]}}", request.Body);
        Assert.IsEmpty(Warnings);
    }

    [TestMethod]
    public async Task Create_WhenTheServerRejectsTheFields_ReturnsFieldErrorsAndLogsAWarning()
    {
        var componentId = Guid.CreateVersion7();
        Server.Problem(HttpMethod.Post, "/api/boards", HttpStatusCode.BadRequest, "One or more validation errors occurred.", Json.Errors("Description", "The Description field is required."));

        var result = await Handler<CreateBoardHandler>().HandleAsync(new CreateBoardRequest { Description = "Main", Length = 120.5m, Width = 80m, ComponentIds = [componentId] }, CancellationToken);

        var error = Failure<SmtOrders.Contracts.Common.IdResponse, FieldValidationError>(result);
        CollectionAssert.AreEqual(new[] { "The Description field is required." }, error.Errors["Description"]);
        Assert.ContainsSingle(Warnings);
    }

    [TestMethod]
    public async Task Update_PutsToTheItemRouteWithTheBody()
    {
        var entityId = Guid.CreateVersion7();
        var componentId = Guid.CreateVersion7();
        Server.Respond(HttpMethod.Put, $"/api/boards/{entityId}", HttpStatusCode.OK, Json.Id(entityId));

        var result = await Handler<UpdateBoardHandler>().HandleAsync(entityId, new UpdateBoardRequest { Description = "Main B", Length = 130m, Width = 85.25m, AddComponentIds = [componentId] }, CancellationToken);

        Assert.AreEqual(entityId, Success(result).Id);
        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Put, $"/api/boards/{entityId}"));
        Assert.AreEqual($"{{\"description\":\"Main B\",\"length\":130,\"width\":85.25,\"addComponentIds\":[\"{componentId}\"],\"removeComponentIds\":[]}}", request.Body);
    }

    [TestMethod]
    public async Task Update_WhenTheItemIsGone_ReturnsNotFoundAndLogsAWarning()
    {
        var entityId = Guid.CreateVersion7();
        var componentId = Guid.CreateVersion7();
        Server.Problem(HttpMethod.Put, $"/api/boards/{entityId}", HttpStatusCode.NotFound, "It was not found.");

        var result = await Handler<UpdateBoardHandler>().HandleAsync(entityId, new UpdateBoardRequest { Description = "Main B", Length = 130m, Width = 85.25m, AddComponentIds = [componentId] }, CancellationToken);

        Assert.AreEqual("It was not found.", Failure<SmtOrders.Contracts.Common.IdResponse, NotFoundError>(result).Title);
        Assert.Contains("Updating a board", Assert.ContainsSingle(Warnings).Message);
    }

    [TestMethod]
    public async Task Delete_SendsADeleteToTheItemRoute()
    {
        var entityId = Guid.CreateVersion7();
        Server.Respond(HttpMethod.Delete, $"/api/boards/{entityId}", HttpStatusCode.NoContent);

        var result = await Handler<DeleteBoardHandler>().HandleAsync(entityId, CancellationToken);

        Assert.AreEqual(Unit.Value, Success(result));
        Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Delete, $"/api/boards/{entityId}"));
        Assert.IsEmpty(Warnings);
    }

    [TestMethod]
    public async Task Delete_WhenTheItemIsInUse_ReturnsTheConflictReasonsAndLogsAWarning()
    {
        var entityId = Guid.CreateVersion7();
        Server.Problem(HttpMethod.Delete, $"/api/boards/{entityId}", HttpStatusCode.Conflict, "It is in use.", Json.Reasons("Used by A."));

        var result = await Handler<DeleteBoardHandler>().HandleAsync(entityId, CancellationToken);

        var error = Failure<Unit, ConflictError>(result);
        CollectionAssert.AreEqual(new[] { "Used by A." }, error.Reasons.ToArray());
        Assert.Contains("Deleting a board", Assert.ContainsSingle(Warnings).Message);
    }

    [TestMethod]
    public async Task Delete_WhenCancelled_ThrowsOperationCanceled()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => Handler<DeleteBoardHandler>().HandleAsync(Guid.CreateVersion7(), cancelled.Token));
        Assert.IsEmpty(Server.Requests);
    }
}
