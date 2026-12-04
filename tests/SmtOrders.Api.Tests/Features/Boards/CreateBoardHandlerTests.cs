using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class CreateBoardHandlerTests(TestContext testContext)
{
    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();

    private readonly FakeLogger<CreateBoardHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingOrder_AddsBoardSavesAndReturnsItsId()
    {
        var orderId = Guid.CreateVersion7();
        orders.ExistsAsync(orderId, CancellationToken).Returns(true);
        Board? added = null;
        boards.When(repo => repo.Add(Arg.Any<Board>())).Do(call => added = call.Arg<Board>());
        var request = new CreateBoardRequest { OrderId = orderId, Description = "Main board", Length = 120.5m, Width = 80m };

        var result = await new CreateBoardHandler(boards, orders, logger).HandleAsync(request, CancellationToken);

        var response = ResultAssert.Succeeded(result);
        Assert.IsNotNull(added);
        Assert.AreEqual(added.Id, response.Id);
        Assert.AreEqual(orderId, added.OrderId);
        Assert.AreEqual("Main board", added.Description);
        Assert.AreEqual(120.5m, added.Length);
        Assert.AreEqual(80m, added.Width);
        Assert.AreEqual(7, response.Id.Version);
        await boards.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ExistingOrder_LogsCreationWithBothIds()
    {
        var orderId = Guid.CreateVersion7();
        orders.ExistsAsync(orderId, CancellationToken).Returns(true);
        var request = new CreateBoardRequest { OrderId = orderId, Description = "Main board", Length = 1m, Width = 1m };

        var result = await new CreateBoardHandler(boards, orders, logger).HandleAsync(request, CancellationToken);

        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(ResultAssert.Succeeded(result).Id.ToString(), record.Message);
        Assert.Contains(orderId.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownOrder_ReturnsNotFoundAndDoesNotAddOrSave()
    {
        var orderId = Guid.CreateVersion7();
        orders.ExistsAsync(orderId, CancellationToken).Returns(false);
        var request = new CreateBoardRequest { OrderId = orderId, Description = "Main board", Length = 1m, Width = 1m };

        var result = await new CreateBoardHandler(boards, orders, logger).HandleAsync(request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, NotFoundError>(result);
        Assert.Contains(orderId.ToString(), error.Title);
        Assert.Contains("Order", error.Title);
        boards.DidNotReceive().Add(Arg.Any<Board>());
        await boards.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
