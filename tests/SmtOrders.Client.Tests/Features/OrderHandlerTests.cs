using SmtOrders.Contracts.Common;
using SmtOrders.Client.Common.Api;
using System.Net;
using SmtOrders.Client.Common.Results;
using SmtOrders.Client.Features.Orders;
using SmtOrders.Client.Tests.Support;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Tests.Features;

[TestClass]
public sealed class OrderHandlerTests(TestContext testContext) : HandlerTestBase(testContext)
{
    [TestMethod]
    public async Task Get_Succeeds_ReturnsTheItemsWithoutWarnings()
    {
        var entityId = Guid.CreateVersion7();
        var boardId = Guid.CreateVersion7();
        Server.Respond(HttpMethod.Get, "/api/orders", HttpStatusCode.OK, Json.List(Json.Order(entityId, "Batch 42", "2026-12-04T08:00:00+00:00", Json.Board(boardId, "Main", 120.5m, 80m))));

        var result = await Handler<GetOrdersHandler>().HandleAsync(new ListRequest(1, 5), null, CancellationToken);

        var items = Success(result).Items;
        Assert.HasCount(1, items);
        Assert.AreEqual(entityId, items[0].Id);
        Assert.IsEmpty(Warnings);
    }

    [TestMethod]
    public async Task Get_WhenTheServerFails_ReturnsAnUnexpectedErrorAndLogsAWarning()
    {
        Server.Respond(HttpMethod.Get, "/api/orders", HttpStatusCode.InternalServerError);

        var result = await Handler<GetOrdersHandler>().HandleAsync(new ListRequest(1, 5), null, CancellationToken);

        Failure<PagedResponse<OrderResponse>, UnexpectedError>(result);
        var warning = Assert.ContainsSingle(Warnings);
        Assert.Contains("Loading the orders", warning.Message);
        Assert.Contains("UnexpectedError", warning.Message);
    }

    [TestMethod]
    public async Task Get_WhenTheServerIsUnreachable_ReturnsAnUnavailableError()
    {
        Server.Fail(HttpMethod.Get, "/api/orders", new HttpRequestException("down"));

        var result = await Handler<GetOrdersHandler>().HandleAsync(new ListRequest(1, 5), null, CancellationToken);

        Failure<PagedResponse<OrderResponse>, UnavailableError>(result);
    }

    [TestMethod]
    public async Task Create_PostsTheCamelCaseBodyAndReturnsTheNewId()
    {
        var newId = Guid.CreateVersion7();
        var boardId = Guid.CreateVersion7();
        var date = new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero);
        Server.Respond(HttpMethod.Post, "/api/orders", HttpStatusCode.Created, Json.Id(newId));

        var result = await Handler<CreateOrderHandler>().HandleAsync(new CreateOrderRequest { Description = "Batch 42", OrderDate = date, BoardIds = [boardId] }, CancellationToken);

        Assert.AreEqual(newId, Success(result).Id);
        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Post, "/api/orders"));
        Assert.AreEqual($"{{\"description\":\"Batch 42\",\"orderDate\":\"2026-12-04T08:00:00+00:00\",\"boardIds\":[\"{boardId}\"]}}", request.Body);
        Assert.IsEmpty(Warnings);
    }

    [TestMethod]
    public async Task Create_WhenTheServerRejectsTheFields_ReturnsFieldErrorsAndLogsAWarning()
    {
        var boardId = Guid.CreateVersion7();
        var date = new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero);
        Server.Problem(HttpMethod.Post, "/api/orders", HttpStatusCode.BadRequest, "One or more validation errors occurred.", Json.Errors("Description", "The Description field is required."));

        var result = await Handler<CreateOrderHandler>().HandleAsync(new CreateOrderRequest { Description = "Batch 42", OrderDate = date, BoardIds = [boardId] }, CancellationToken);

        var error = Failure<SmtOrders.Contracts.Common.IdResponse, FieldValidationError>(result);
        CollectionAssert.AreEqual(new[] { "The Description field is required." }, error.Errors["Description"]);
        Assert.ContainsSingle(Warnings);
    }

    [TestMethod]
    public async Task Update_PutsToTheItemRouteWithTheBody()
    {
        var entityId = Guid.CreateVersion7();
        var boardId = Guid.CreateVersion7();
        var date = new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero);
        Server.Respond(HttpMethod.Put, $"/api/orders/{entityId}", HttpStatusCode.OK, Json.Id(entityId));

        var result = await Handler<UpdateOrderHandler>().HandleAsync(entityId, new UpdateOrderRequest { Description = "Batch 43", OrderDate = date, AddBoardIds = [boardId] }, CancellationToken);

        Assert.AreEqual(entityId, Success(result).Id);
        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Put, $"/api/orders/{entityId}"));
        Assert.AreEqual($"{{\"description\":\"Batch 43\",\"orderDate\":\"2026-12-04T08:00:00+00:00\",\"addBoardIds\":[\"{boardId}\"],\"removeBoardIds\":[]}}", request.Body);
    }

    [TestMethod]
    public async Task Update_WhenTheItemIsGone_ReturnsNotFoundAndLogsAWarning()
    {
        var entityId = Guid.CreateVersion7();
        var boardId = Guid.CreateVersion7();
        var date = new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero);
        Server.Problem(HttpMethod.Put, $"/api/orders/{entityId}", HttpStatusCode.NotFound, "It was not found.");

        var result = await Handler<UpdateOrderHandler>().HandleAsync(entityId, new UpdateOrderRequest { Description = "Batch 43", OrderDate = date, AddBoardIds = [boardId] }, CancellationToken);

        Assert.AreEqual("It was not found.", Failure<SmtOrders.Contracts.Common.IdResponse, NotFoundError>(result).Title);
        Assert.Contains("Updating an order", Assert.ContainsSingle(Warnings).Message);
    }

    [TestMethod]
    public async Task Delete_SendsADeleteToTheItemRoute()
    {
        var entityId = Guid.CreateVersion7();
        Server.Respond(HttpMethod.Delete, $"/api/orders/{entityId}", HttpStatusCode.NoContent);

        var result = await Handler<DeleteOrderHandler>().HandleAsync(entityId, CancellationToken);

        Assert.AreEqual(Unit.Value, Success(result));
        Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Delete, $"/api/orders/{entityId}"));
        Assert.IsEmpty(Warnings);
    }

    [TestMethod]
    public async Task Delete_WhenTheItemIsInUse_ReturnsTheConflictReasonsAndLogsAWarning()
    {
        var entityId = Guid.CreateVersion7();
        Server.Problem(HttpMethod.Delete, $"/api/orders/{entityId}", HttpStatusCode.Conflict, "It is in use.", Json.Reasons("Used by A."));

        var result = await Handler<DeleteOrderHandler>().HandleAsync(entityId, CancellationToken);

        var error = Failure<Unit, ConflictError>(result);
        CollectionAssert.AreEqual(new[] { "Used by A." }, error.Reasons.ToArray());
        Assert.Contains("Deleting an order", Assert.ContainsSingle(Warnings).Message);
    }

    [TestMethod]
    public async Task Delete_WhenCancelled_ThrowsOperationCanceled()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => Handler<DeleteOrderHandler>().HandleAsync(Guid.CreateVersion7(), cancelled.Token));
        Assert.IsEmpty(Server.Requests);
    }
}
