using Microsoft.Extensions.Logging.Abstractions;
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
        var shared = TestData.NewBoard("Shared", TestData.NewComponent());
        var first = TestData.NewOrder("First", shared);
        var second = TestData.NewOrder("Second", shared);
        repository.GetAllWithBoardsAndComponentsAsync(CancellationToken).Returns(new List<Order> { first, second });

        var result = await new GetOrdersHandler(repository, NullLogger<GetOrdersHandler>.Instance).HandleAsync(CancellationToken);

        var responses = ResultAssert.Succeeded(result);
        Assert.HasCount(2, responses);
        Assert.AreEqual("First", responses[0].Description);
        Assert.AreEqual("Second", responses[1].Description);
        Assert.AreEqual(shared.Id, Assert.ContainsSingle(responses[0].Boards).Id);
        Assert.AreEqual(shared.Id, Assert.ContainsSingle(responses[1].Boards).Id);
        Assert.ContainsSingle(responses[0].Boards[0].Components);
    }

    [TestMethod]
    public async Task HandleAsync_NoOrders_ReturnsEmptyList()
    {
        repository.GetAllWithBoardsAndComponentsAsync(CancellationToken).Returns(new List<Order>());

        var result = await new GetOrdersHandler(repository, NullLogger<GetOrdersHandler>.Instance).HandleAsync(CancellationToken);

        Assert.IsEmpty(ResultAssert.Succeeded(result));
    }
}
