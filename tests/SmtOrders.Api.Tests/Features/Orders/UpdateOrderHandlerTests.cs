using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class UpdateOrderHandlerTests(TestContext testContext)
{
    private static readonly DateTimeOffset NewDate = new(2027, 1, 15, 10, 0, 0, TimeSpan.Zero);

    private readonly IOrderRepository repository = Substitute.For<IOrderRepository>();

    private readonly FakeLogger<UpdateOrderHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingOrder_UpdatesFieldsSavesAndReturnsId()
    {
        var order = TestData.NewOrder("Old description");
        repository.FindAsync(order.Id, CancellationToken).Returns(order);
        var request = new UpdateOrderRequest { Description = "New description", OrderDate = NewDate };

        var result = await new UpdateOrderHandler(repository, logger).HandleAsync(order.Id, request, CancellationToken);

        Assert.AreEqual(order.Id, ResultAssert.Succeeded(result).Id);
        Assert.AreEqual("New description", order.Description);
        Assert.AreEqual(NewDate, order.OrderDate);
        await repository.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ExistingOrder_LogsUpdate()
    {
        var order = TestData.NewOrder();
        repository.FindAsync(order.Id, CancellationToken).Returns(order);
        var request = new UpdateOrderRequest { Description = "New", OrderDate = NewDate };

        await new UpdateOrderHandler(repository, logger).HandleAsync(order.Id, request, CancellationToken);

        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(order.Id.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownOrder_ReturnsNotFoundAndDoesNotSave()
    {
        var id = Guid.CreateVersion7();
        repository.FindAsync(id, CancellationToken).Returns((Order?)null);
        var request = new UpdateOrderRequest { Description = "New", OrderDate = NewDate };

        var result = await new UpdateOrderHandler(repository, logger).HandleAsync(id, request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.IsEmpty(logger.Collector.GetSnapshot());
    }
}
