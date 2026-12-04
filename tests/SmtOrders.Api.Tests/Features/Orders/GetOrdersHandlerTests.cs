using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class GetOrdersHandlerTests(TestContext testContext)
{
    private readonly IOrderRepository repository = Substitute.For<IOrderRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingOrders_ReturnsEveryOrderWithItsTreeInRepositoryOrder()
    {
        var first = TestData.NewOrder("First");
        var board = TestData.NewBoard(first.Id);
        board.Components.Add(TestData.NewComponent(board.Id));
        first.Boards.Add(board);
        var second = TestData.NewOrder("Second");
        repository.GetAllWithBoardsAndComponentsAsync(CancellationToken).Returns(new List<Order> { first, second });

        var result = await new GetOrdersHandler(repository).HandleAsync(CancellationToken);

        var responses = ResultAssert.Succeeded(result);
        Assert.HasCount(2, responses);
        Assert.AreEqual("First", responses[0].Description);
        Assert.AreEqual("Second", responses[1].Description);
        Assert.ContainsSingle(Assert.ContainsSingle(responses[0].Boards).Components);
        Assert.IsEmpty(responses[1].Boards);
    }

    [TestMethod]
    public async Task HandleAsync_NoOrders_ReturnsEmptyList()
    {
        repository.GetAllWithBoardsAndComponentsAsync(CancellationToken).Returns(new List<Order>());

        var result = await new GetOrdersHandler(repository).HandleAsync(CancellationToken);

        Assert.IsEmpty(ResultAssert.Succeeded(result));
    }
}
