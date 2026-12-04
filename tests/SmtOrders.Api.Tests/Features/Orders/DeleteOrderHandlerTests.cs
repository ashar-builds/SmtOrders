using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class DeleteOrderHandlerTests(TestContext testContext)
{
    private readonly IOrderRepository repository = Substitute.For<IOrderRepository>();

    private readonly FakeLogger<DeleteOrderHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_OrderWithoutBoards_RemovesSavesAndLogs()
    {
        var order = TestData.NewOrder();
        repository.GetWithBoardsAsync(order.Id, CancellationToken).Returns(order);

        var result = await new DeleteOrderHandler(repository, logger).HandleAsync(order.Id, CancellationToken);

        Assert.AreEqual(Unit.Value, ResultAssert.Succeeded(result));
        repository.Received(1).Remove(order);
        await repository.Received(1).SaveChangesAsync(CancellationToken);
        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual(LogLevel.Information, record.Level);
    }

    [TestMethod]
    public async Task HandleAsync_OrderWithBoards_ReturnsConflictListingEachBoard()
    {
        var order = TestData.NewOrder();
        var first = TestData.NewBoard(order.Id, "Front panel");
        var second = TestData.NewBoard(order.Id, "Rear panel");
        order.Boards.Add(first);
        order.Boards.Add(second);
        repository.GetWithBoardsAsync(order.Id, CancellationToken).Returns(order);

        var result = await new DeleteOrderHandler(repository, logger).HandleAsync(order.Id, CancellationToken);

        var error = ResultAssert.Failed<Unit, ConflictError>(result);
        Assert.Contains("cannot be deleted", error.Title);
        Assert.HasCount(2, error.Reasons);
        Assert.Contains(first.Id.ToString(), error.Reasons[0]);
        Assert.Contains("Front panel", error.Reasons[0]);
        Assert.Contains(second.Id.ToString(), error.Reasons[1]);
        Assert.Contains("Rear panel", error.Reasons[1]);
    }

    [TestMethod]
    public async Task HandleAsync_OrderWithBoards_DoesNotRemoveOrSaveAndLogsWarning()
    {
        var order = TestData.NewOrder();
        order.Boards.Add(TestData.NewBoard(order.Id));
        repository.GetWithBoardsAsync(order.Id, CancellationToken).Returns(order);

        await new DeleteOrderHandler(repository, logger).HandleAsync(order.Id, CancellationToken);

        repository.DidNotReceive().Remove(Arg.Any<Order>());
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual(LogLevel.Warning, record.Level);
        Assert.Contains(order.Id.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownOrder_ReturnsNotFoundAndDoesNothing()
    {
        var id = Guid.CreateVersion7();
        repository.GetWithBoardsAsync(id, CancellationToken).Returns((Order?)null);

        var result = await new DeleteOrderHandler(repository, logger).HandleAsync(id, CancellationToken);

        var error = ResultAssert.Failed<Unit, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
        repository.DidNotReceive().Remove(Arg.Any<Order>());
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
