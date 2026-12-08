using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class DeleteOrderHandlerTests(TestContext testContext)
{
    private readonly IOrderRepository repository = Substitute.For<IOrderRepository>();

    private readonly FakeLogger<DeleteOrderHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingOrder_RemovesSavesAndLogs()
    {
        var order = TestData.NewOrder();
        repository.FindAsync(order.Id, CancellationToken).Returns(order);

        var result = await new DeleteOrderHandler(repository, logger).HandleAsync(order.Id, CancellationToken);

        Assert.AreEqual(Unit.Value, ResultAssert.Succeeded(result));
        repository.Received(1).Remove(order);
        await repository.Received(1).SaveChangesAsync(CancellationToken);
        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(order.Id.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_OrderWithBoards_IsStillDeletedBecauseBoardsAreOnlyReleased()
    {
        var order = TestData.NewOrder("Order", TestData.NewBoard("Front"), TestData.NewBoard("Rear"));
        repository.FindAsync(order.Id, CancellationToken).Returns(order);

        var result = await new DeleteOrderHandler(repository, logger).HandleAsync(order.Id, CancellationToken);

        Assert.AreEqual(Unit.Value, ResultAssert.Succeeded(result));
        repository.Received(1).Remove(order);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownOrder_ReturnsNotFoundAndDoesNothing()
    {
        var id = Guid.CreateVersion7();
        repository.FindAsync(id, CancellationToken).Returns((Order?)null);

        var result = await new DeleteOrderHandler(repository, logger).HandleAsync(id, CancellationToken);

        var error = ResultAssert.Failed<Unit, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
        repository.DidNotReceive().Remove(Arg.Any<Order>());
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.AreEqual(LogLevel.Warning, Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information)).Level);
    }
}
