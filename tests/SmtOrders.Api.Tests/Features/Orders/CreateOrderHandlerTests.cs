using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class CreateOrderHandlerTests(TestContext testContext)
{
    private static readonly DateTimeOffset OrderDate = new(2026, 12, 4, 8, 30, 0, TimeSpan.Zero);

    private readonly IOrderRepository repository = Substitute.For<IOrderRepository>();

    private readonly FakeLogger<CreateOrderHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ValidRequest_AddsOrderSavesAndReturnsItsId()
    {
        Order? added = null;
        repository.When(repo => repo.Add(Arg.Any<Order>())).Do(call => added = call.Arg<Order>());
        var request = new CreateOrderRequest { Description = "Batch 42", OrderDate = OrderDate };

        var result = await new CreateOrderHandler(repository, logger).HandleAsync(request, CancellationToken);

        var response = ResultAssert.Succeeded(result);
        Assert.IsNotNull(added);
        Assert.AreEqual(added.Id, response.Id);
        Assert.AreEqual("Batch 42", added.Description);
        Assert.AreEqual(OrderDate, added.OrderDate);
        Assert.AreNotEqual(Guid.Empty, response.Id);
        await repository.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ValidRequest_LogsCreationWithOrderId()
    {
        var request = new CreateOrderRequest { Description = "Batch 42", OrderDate = OrderDate };

        var result = await new CreateOrderHandler(repository, logger).HandleAsync(request, CancellationToken);

        var id = ResultAssert.Succeeded(result).Id;
        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(id.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_EveryCall_GeneratesAVersion7Id()
    {
        var request = new CreateOrderRequest { Description = "Batch 42", OrderDate = OrderDate };
        var handler = new CreateOrderHandler(repository, logger);

        var first = ResultAssert.Succeeded(await handler.HandleAsync(request, CancellationToken)).Id;
        var second = ResultAssert.Succeeded(await handler.HandleAsync(request, CancellationToken)).Id;

        Assert.AreEqual(7, first.Version);
        Assert.AreEqual(7, second.Version);
        Assert.AreNotEqual(first, second);
    }
}
