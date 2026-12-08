using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Api.Tests.Common.Handlers;

[TestClass]
public sealed class HandlerLoggingTests(TestContext testContext)
{
    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();
    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    private static IReadOnlyList<FakeLogRecord> Records<T>(FakeLogger<T> logger) => logger.Collector.GetSnapshot();

    [TestMethod]
    public async Task InvalidInput_IsAWarningWithTheReason()
    {
        var logger = new FakeLogger<GetOrderByIdHandler>();

        await new GetOrderByIdHandler(orders, logger).HandleAsync(Guid.Empty, CancellationToken);

        CollectionAssert.AreEqual(new[] { LogLevel.Debug, LogLevel.Warning }, Records(logger).Select(record => record.Level).ToArray());
        Assert.Contains("must not be the empty id", Records(logger)[^1].Message);
    }

    [TestMethod]
    public async Task UnknownId_IsAWarningNamingTheId()
    {
        var logger = new FakeLogger<GetOrderByIdHandler>();
        var id = Guid.CreateVersion7();
        orders.GetSummaryAsync(id, CancellationToken).Returns((OrderResponse?)null);

        await new GetOrderByIdHandler(orders, logger).HandleAsync(id, CancellationToken);

        Assert.AreEqual(LogLevel.Warning, Records(logger)[^1].Level);
        Assert.Contains($"Reading an order rejected because {id} was not found", Records(logger)[^1].Message);
    }

    [TestMethod]
    public async Task UnknownSelection_IsAWarningNamingTheMissingIds()
    {
        var logger = new FakeLogger<CreateOrderHandler>();
        var missing = Guid.CreateVersion7();
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board>());
        var request = new CreateOrderRequest { Description = "Batch", OrderDate = DateTimeOffset.UnixEpoch, BoardIds = [missing] };

        await new CreateOrderHandler(orders, boards, logger).HandleAsync(request, CancellationToken);

        Assert.AreEqual(LogLevel.Warning, Records(logger)[^1].Level);
        Assert.Contains(missing.ToString(), Records(logger)[^1].Message);
    }

    [TestMethod]
    public async Task List_LogsHowManyItReturned()
    {
        var logger = new FakeLogger<GetOrdersHandler>();
        var query = new OrderQuery();
        orders.GetPageAsync(query, CancellationToken).Returns(new SmtOrders.Contracts.Common.PagedResponse<OrderResponse>([], 0, 1, 20));

        await new GetOrdersHandler(orders, logger).HandleAsync(query, CancellationToken);

        var outcome = Records(logger)[^1];
        Assert.AreEqual(LogLevel.Information, outcome.Level);
        Assert.AreEqual("Returned 0 of 0 orders (page 1)", outcome.Message);
    }
}
