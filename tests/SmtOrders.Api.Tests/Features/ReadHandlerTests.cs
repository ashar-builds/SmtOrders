using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features;

[TestClass]
public sealed class ReadHandlerTests(TestContext testContext)
{
    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task GetOrders_ReturnsThePageOfTheRepository()
    {
        var repository = Substitute.For<IOrderRepository>();
        var query = new OrderQuery { Page = 2 };
        var page = new PagedResponse<OrderResponse>([new OrderResponse(Guid.CreateVersion7(), "one", DateTimeOffset.UnixEpoch, 2)], 21, 2, 20);
        repository.GetPageAsync(query, CancellationToken).Returns(page);

        var result = await new GetOrdersHandler(repository, NullLogger<GetOrdersHandler>.Instance).HandleAsync(query, CancellationToken);

        Assert.AreSame(page, ResultAssert.Succeeded(result));
    }

    [TestMethod]
    public async Task GetOrders_WithAnInvalidPageSize_DoesNotQuery()
    {
        var repository = Substitute.For<IOrderRepository>();

        var result = await new GetOrdersHandler(repository, NullLogger<GetOrdersHandler>.Instance)
            .HandleAsync(new OrderQuery { PageSize = 101 }, CancellationToken);

        ResultAssert.Failed<PagedResponse<OrderResponse>, ValidationError>(result);
        Assert.IsEmpty(repository.ReceivedCalls());
    }

    [TestMethod]
    public async Task GetOrderById_ReturnsTheItemOrNotFound()
    {
        var repository = Substitute.For<IOrderRepository>();
        var item = new OrderResponse(Guid.CreateVersion7(), "one", DateTimeOffset.UnixEpoch, 2);
        repository.GetSummaryAsync(item.Id, CancellationToken).Returns(item);
        var handler = new GetOrderByIdHandler(repository, NullLogger<GetOrderByIdHandler>.Instance);

        Assert.AreSame(item, ResultAssert.Succeeded(await handler.HandleAsync(item.Id, CancellationToken)));
        ResultAssert.Failed<OrderResponse, NotFoundError>(await handler.HandleAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetBoards_ReturnsThePageOfTheRepository()
    {
        var repository = Substitute.For<IBoardRepository>();
        var query = new BoardQuery { Page = 2 };
        var page = new PagedResponse<BoardResponse>([new BoardResponse(Guid.CreateVersion7(), "one", 1m, 1m, 2)], 21, 2, 20);
        repository.GetPageAsync(query, CancellationToken).Returns(page);

        var result = await new GetBoardsHandler(repository, NullLogger<GetBoardsHandler>.Instance).HandleAsync(query, CancellationToken);

        Assert.AreSame(page, ResultAssert.Succeeded(result));
    }

    [TestMethod]
    public async Task GetBoards_WithAnInvalidPageSize_DoesNotQuery()
    {
        var repository = Substitute.For<IBoardRepository>();

        var result = await new GetBoardsHandler(repository, NullLogger<GetBoardsHandler>.Instance)
            .HandleAsync(new BoardQuery { PageSize = 101 }, CancellationToken);

        ResultAssert.Failed<PagedResponse<BoardResponse>, ValidationError>(result);
        Assert.IsEmpty(repository.ReceivedCalls());
    }

    [TestMethod]
    public async Task GetBoardById_ReturnsTheItemOrNotFound()
    {
        var repository = Substitute.For<IBoardRepository>();
        var item = new BoardResponse(Guid.CreateVersion7(), "one", 1m, 1m, 2);
        repository.GetSummaryAsync(item.Id, CancellationToken).Returns(item);
        var handler = new GetBoardByIdHandler(repository, NullLogger<GetBoardByIdHandler>.Instance);

        Assert.AreSame(item, ResultAssert.Succeeded(await handler.HandleAsync(item.Id, CancellationToken)));
        ResultAssert.Failed<BoardResponse, NotFoundError>(await handler.HandleAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetComponents_ReturnsThePageOfTheRepository()
    {
        var repository = Substitute.For<IComponentRepository>();
        var query = new ComponentQuery { Page = 2 };
        var page = new PagedResponse<ComponentResponse>([new ComponentResponse(Guid.CreateVersion7(), "one", 3)], 21, 2, 20);
        repository.GetPageAsync(query, CancellationToken).Returns(page);

        var result = await new GetComponentsHandler(repository, NullLogger<GetComponentsHandler>.Instance).HandleAsync(query, CancellationToken);

        Assert.AreSame(page, ResultAssert.Succeeded(result));
    }

    [TestMethod]
    public async Task GetComponents_WithAnInvalidPageSize_DoesNotQuery()
    {
        var repository = Substitute.For<IComponentRepository>();

        var result = await new GetComponentsHandler(repository, NullLogger<GetComponentsHandler>.Instance)
            .HandleAsync(new ComponentQuery { PageSize = 101 }, CancellationToken);

        ResultAssert.Failed<PagedResponse<ComponentResponse>, ValidationError>(result);
        Assert.IsEmpty(repository.ReceivedCalls());
    }

    [TestMethod]
    public async Task GetComponentById_ReturnsTheItemOrNotFound()
    {
        var repository = Substitute.For<IComponentRepository>();
        var item = new ComponentResponse(Guid.CreateVersion7(), "one", 3);
        repository.GetSummaryAsync(item.Id, CancellationToken).Returns(item);
        var handler = new GetComponentByIdHandler(repository, NullLogger<GetComponentByIdHandler>.Instance);

        Assert.AreSame(item, ResultAssert.Succeeded(await handler.HandleAsync(item.Id, CancellationToken)));
        ResultAssert.Failed<ComponentResponse, NotFoundError>(await handler.HandleAsync(Guid.CreateVersion7(), CancellationToken));
    }
}
