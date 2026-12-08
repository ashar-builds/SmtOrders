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
    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();
    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();
    private readonly FakeLogger<UpdateOrderHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    private UpdateOrderHandler Handler => new(orders, boards, logger);

    private static UpdateOrderRequest Request(Guid[]? add = null, Guid[]? remove = null) =>
        new() { Description = "New", OrderDate = new DateTimeOffset(2026, 12, 9, 8, 0, 0, TimeSpan.Zero), AddBoardIds = add ?? [], RemoveBoardIds = remove ?? [] };

    private Order Existing(int total, params Board[] links)
    {
        var order = TestData.NewOrder("Old");
        orders.FindAsync(order.Id, CancellationToken).Returns(order);
        orders.CountBoardsAsync(order.Id, CancellationToken).Returns(total);
        orders.When(repository => repository.LoadBoardsAsync(order, Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken))
            .Do(_ =>
            {
                foreach (var link in links)
                {
                    order.Boards.Add(link);
                }
            });
        return order;
    }

    private void Found(params Board[] found) =>
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(found.ToList());

    [TestMethod]
    public async Task HandleAsync_AddsRemovesAndSaves()
    {
        var removed = TestData.NewBoard("removed");
        var added = TestData.NewBoard("added");
        var order = Existing(total: 3, removed);
        Found(added);

        var result = await Handler.HandleAsync(order.Id, Request([added.Id], [removed.Id]), CancellationToken);

        Assert.AreEqual(order.Id, ResultAssert.Succeeded(result).Id);
        Assert.AreSame(added, Assert.ContainsSingle(order.Boards));
        Assert.AreEqual("New", order.Description);
        await orders.Received(1).LoadBoardsAsync(order, Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Count == 2), CancellationToken);
        await orders.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_RemovingTheLastBoard_IsRejectedAndNothingIsSaved()
    {
        var only = TestData.NewBoard("only");
        var order = Existing(total: 1, only);
        Found();

        var result = await Handler.HandleAsync(order.Id, Request(remove: [only.Id]), CancellationToken);

        var error = ResultAssert.Failed<IdResponse, ValidationError>(result);
        Assert.AreEqual("An order needs at least one board.", Assert.ContainsSingle(error.Reasons));
        await orders.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.AreEqual("Old", order.Description);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownBoardToAdd_ReturnsNotFoundAndSavesNothing()
    {
        var missing = Guid.CreateVersion7();
        var order = Existing(total: 1);
        Found();

        var result = await Handler.HandleAsync(order.Id, Request([missing]), CancellationToken);

        Assert.Contains(missing.ToString(), ResultAssert.Failed<IdResponse, NotFoundError>(result).Title);
        await orders.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task HandleAsync_UnknownOrder_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();

        var result = await Handler.HandleAsync(id, Request(), CancellationToken);

        Assert.Contains(id.ToString(), ResultAssert.Failed<IdResponse, NotFoundError>(result).Title);
        Assert.AreEqual(LogLevel.Warning, logger.Collector.GetSnapshot()[^1].Level);
    }
}
