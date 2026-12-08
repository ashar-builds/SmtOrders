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
public sealed class CreateOrderHandlerTests(TestContext testContext)
{
    private static readonly DateTimeOffset OrderDate = new(2026, 12, 4, 8, 30, 0, TimeSpan.Zero);

    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();

    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly FakeLogger<CreateOrderHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingBoards_AddsOrderWithThemSavesAndReturnsItsId()
    {
        var front = TestData.NewBoard("Front");
        var rear = TestData.NewBoard("Rear");
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board> { front, rear });
        Order? added = null;
        orders.When(repo => repo.Add(Arg.Any<Order>())).Do(call => added = call.Arg<Order>());
        var request = new CreateOrderRequest { Description = "Batch 42", OrderDate = OrderDate, BoardIds = [front.Id, rear.Id] };

        var result = await new CreateOrderHandler(orders, boards, logger).HandleAsync(request, CancellationToken);

        var response = ResultAssert.Succeeded(result);
        Assert.IsNotNull(added);
        Assert.AreEqual(added.Id, response.Id);
        Assert.AreEqual("Batch 42", added.Description);
        Assert.AreEqual(OrderDate, added.OrderDate);
        CollectionAssert.AreEquivalent(new[] { front, rear }, added.Boards.ToArray());
        Assert.AreEqual(7, response.Id.Version);
        await orders.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ExistingBoards_AsksTheRepositoryForExactlyTheRequestedIds()
    {
        var board = TestData.NewBoard();
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board> { board });
        var request = new CreateOrderRequest { Description = "Batch", OrderDate = OrderDate, BoardIds = [board.Id] };

        await new CreateOrderHandler(orders, boards, logger).HandleAsync(request, CancellationToken);

        await boards.Received(1).GetByIdsAsync(
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Count == 1 && ids.Contains(board.Id)),
            CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ExistingBoards_LogsCreationWithCount()
    {
        var board = TestData.NewBoard();
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board> { board });
        var request = new CreateOrderRequest { Description = "Batch", OrderDate = OrderDate, BoardIds = [board.Id] };

        var result = await new CreateOrderHandler(orders, boards, logger).HandleAsync(request, CancellationToken);

        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(ResultAssert.Succeeded(result).Id.ToString(), record.Message);
        Assert.Contains("1 boards", record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_SomeBoardsUnknown_ReturnsNotFoundNamingOnlyTheMissingOnesAndSavesNothing()
    {
        var known = TestData.NewBoard();
        var unknown = Guid.CreateVersion7();
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board> { known });
        var request = new CreateOrderRequest { Description = "Batch", OrderDate = OrderDate, BoardIds = [known.Id, unknown] };

        var result = await new CreateOrderHandler(orders, boards, logger).HandleAsync(request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, NotFoundError>(result);
        Assert.Contains(unknown.ToString(), error.Title);
        Assert.DoesNotContain(known.Id.ToString(), error.Title);
        Assert.Contains("Boards", error.Title);
        orders.DidNotReceive().Add(Arg.Any<Order>());
        await orders.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.AreEqual(LogLevel.Warning, Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information)).Level);
    }
}
