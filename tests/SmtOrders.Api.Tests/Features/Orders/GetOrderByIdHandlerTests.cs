using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class GetOrderByIdHandlerTests(TestContext testContext)
{
    private readonly IOrderRepository repository = Substitute.For<IOrderRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingOrder_ReturnsFullTree()
    {
        var board = TestData.NewBoard("Main board", TestData.NewComponent("Resistor", 12));
        var order = TestData.NewOrder("Batch 42", board);
        repository.GetWithBoardsAndComponentsAsync(order.Id, CancellationToken).Returns(order);

        var result = await new GetOrderByIdHandler(repository, NullLogger<GetOrderByIdHandler>.Instance).HandleAsync(order.Id, CancellationToken);

        var response = ResultAssert.Succeeded(result);
        Assert.AreEqual(order.Id, response.Id);
        Assert.AreEqual("Batch 42", response.Description);
        Assert.AreEqual(order.OrderDate, response.OrderDate);
        var boardResponse = Assert.ContainsSingle(response.Boards);
        Assert.AreEqual(board.Id, boardResponse.Id);
        Assert.AreEqual(100.5m, boardResponse.Length);
        Assert.AreEqual(50.25m, boardResponse.Width);
        var componentResponse = Assert.ContainsSingle(boardResponse.Components);
        Assert.AreEqual("Resistor", componentResponse.Description);
        Assert.AreEqual(12, componentResponse.Quantity);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownOrder_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        repository.GetWithBoardsAndComponentsAsync(id, CancellationToken).Returns((Order?)null);

        var result = await new GetOrderByIdHandler(repository, NullLogger<GetOrderByIdHandler>.Instance).HandleAsync(id, CancellationToken);

        var error = ResultAssert.Failed<OrderResponse, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
    }
}
