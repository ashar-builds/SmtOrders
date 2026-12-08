using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class UpdateOrderHandlerTests(TestContext testContext)
{
    private static readonly DateTimeOffset NewDate = new(2027, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();

    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly FakeLogger<UpdateOrderHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingOrder_UpdatesFieldsReplacesBoardsAndSaves()
    {
        var kept = TestData.NewBoard("Kept");
        var released = TestData.NewBoard("Released");
        var added = TestData.NewBoard("Added");
        var order = TestData.NewOrder("Old", kept, released);
        orders.GetWithBoardsAsync(order.Id, CancellationToken).Returns(order);
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board> { kept, added });
        var request = new UpdateOrderRequest { Description = "New", OrderDate = NewDate, BoardIds = [kept.Id, added.Id] };

        var result = await new UpdateOrderHandler(orders, boards, logger).HandleAsync(order.Id, request, CancellationToken);

        Assert.AreEqual(order.Id, ResultAssert.Succeeded(result).Id);
        Assert.AreEqual("New", order.Description);
        Assert.AreEqual(NewDate, order.OrderDate);
        CollectionAssert.AreEquivalent(new[] { kept, added }, order.Boards.ToArray());
        await orders.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ExistingOrder_LogsUpdateWithCount()
    {
        var board = TestData.NewBoard();
        var order = TestData.NewOrder("Order", board);
        orders.GetWithBoardsAsync(order.Id, CancellationToken).Returns(order);
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board> { board });
        var request = new UpdateOrderRequest { Description = "New", OrderDate = NewDate, BoardIds = [board.Id] };

        await new UpdateOrderHandler(orders, boards, logger).HandleAsync(order.Id, request, CancellationToken);

        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(order.Id.ToString(), record.Message);
        Assert.Contains("1 boards", record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownOrder_ReturnsNotFoundWithoutLookingUpBoardsOrSaving()
    {
        var id = Guid.CreateVersion7();
        orders.GetWithBoardsAsync(id, CancellationToken).Returns((Order?)null);
        var request = new UpdateOrderRequest { Description = "New", OrderDate = NewDate, BoardIds = [Guid.CreateVersion7()] };

        var result = await new UpdateOrderHandler(orders, boards, logger).HandleAsync(id, request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
        await boards.DidNotReceive().GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>());
        await orders.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task HandleAsync_SomeBoardsUnknown_ReturnsNotFoundAndLeavesTheOrderUntouched()
    {
        var existing = TestData.NewBoard("Existing");
        var order = TestData.NewOrder("Old", existing);
        var unknown = Guid.CreateVersion7();
        orders.GetWithBoardsAsync(order.Id, CancellationToken).Returns(order);
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board>());
        var request = new UpdateOrderRequest { Description = "New", OrderDate = NewDate, BoardIds = [unknown] };

        var result = await new UpdateOrderHandler(orders, boards, logger).HandleAsync(order.Id, request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, NotFoundError>(result);
        Assert.Contains(unknown.ToString(), error.Title);
        Assert.AreEqual("Old", order.Description);
        Assert.AreSame(existing, Assert.ContainsSingle(order.Boards));
        await orders.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
