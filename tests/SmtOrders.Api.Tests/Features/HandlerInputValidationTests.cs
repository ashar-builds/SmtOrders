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
public sealed class HandlerInputValidationTests(TestContext testContext)
{
    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();
    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();
    private readonly IComponentRepository components = Substitute.For<IComponentRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    private void AssertNothingWasTouched()
    {
        Assert.IsEmpty(orders.ReceivedCalls());
        Assert.IsEmpty(boards.ReceivedCalls());
        Assert.IsEmpty(components.ReceivedCalls());
    }

    [TestMethod]
    public async Task CreateOrder_NullRequest()
    {
        var result = await new CreateOrderHandler(orders, boards, NullLogger<CreateOrderHandler>.Instance).HandleAsync(null!, CancellationToken);

        ResultAssert.Failed<IdResponse, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task UpdateOrder_EmptyId()
    {
        var result = await new UpdateOrderHandler(orders, boards, NullLogger<UpdateOrderHandler>.Instance).HandleAsync(Guid.Empty, null!, CancellationToken);

        ResultAssert.Failed<IdResponse, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task DeleteOrder_EmptyId()
    {
        var result = await new DeleteOrderHandler(orders, NullLogger<DeleteOrderHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        ResultAssert.Failed<Unit, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task GetOrderById_EmptyId()
    {
        var result = await new GetOrderByIdHandler(orders, NullLogger<GetOrderByIdHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        ResultAssert.Failed<OrderResponse, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task GetOrders_NullQuery()
    {
        var result = await new GetOrdersHandler(orders, NullLogger<GetOrdersHandler>.Instance).HandleAsync(null!, CancellationToken);

        ResultAssert.Failed<PagedResponse<OrderResponse>, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task CreateBoard_NullRequest()
    {
        var result = await new CreateBoardHandler(boards, components, NullLogger<CreateBoardHandler>.Instance).HandleAsync(null!, CancellationToken);

        ResultAssert.Failed<IdResponse, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task UpdateBoard_EmptyId()
    {
        var result = await new UpdateBoardHandler(boards, components, NullLogger<UpdateBoardHandler>.Instance).HandleAsync(Guid.Empty, null!, CancellationToken);

        ResultAssert.Failed<IdResponse, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task DeleteBoard_EmptyId()
    {
        var result = await new DeleteBoardHandler(boards, NullLogger<DeleteBoardHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        ResultAssert.Failed<Unit, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task GetBoardById_EmptyId()
    {
        var result = await new GetBoardByIdHandler(boards, NullLogger<GetBoardByIdHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        ResultAssert.Failed<BoardResponse, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task GetBoards_NullQuery()
    {
        var result = await new GetBoardsHandler(boards, NullLogger<GetBoardsHandler>.Instance).HandleAsync(null!, CancellationToken);

        ResultAssert.Failed<PagedResponse<BoardResponse>, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task CreateComponent_NullRequest()
    {
        var result = await new CreateComponentHandler(components, NullLogger<CreateComponentHandler>.Instance).HandleAsync(null!, CancellationToken);

        ResultAssert.Failed<IdResponse, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task UpdateComponent_EmptyId()
    {
        var result = await new UpdateComponentHandler(components, NullLogger<UpdateComponentHandler>.Instance).HandleAsync(Guid.Empty, null!, CancellationToken);

        ResultAssert.Failed<IdResponse, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task DeleteComponent_EmptyId()
    {
        var result = await new DeleteComponentHandler(components, NullLogger<DeleteComponentHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        ResultAssert.Failed<Unit, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task GetComponentById_EmptyId()
    {
        var result = await new GetComponentByIdHandler(components, NullLogger<GetComponentByIdHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        ResultAssert.Failed<ComponentResponse, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task GetComponents_NullQuery()
    {
        var result = await new GetComponentsHandler(components, NullLogger<GetComponentsHandler>.Instance).HandleAsync(null!, CancellationToken);

        ResultAssert.Failed<PagedResponse<ComponentResponse>, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task GetBoards_EmptyFilterId()
    {
        var result = await new GetBoardsHandler(boards, NullLogger<GetBoardsHandler>.Instance).HandleAsync(new BoardQuery { ComponentId = Guid.Empty }, CancellationToken);

        ResultAssert.Failed<PagedResponse<BoardResponse>, ValidationError>(result);
        AssertNothingWasTouched();
    }

    [TestMethod]
    public async Task GetOrders_EmptyBoardFilter()
    {
        var result = await new GetOrdersHandler(orders, NullLogger<GetOrdersHandler>.Instance).HandleAsync(new OrderQuery { BoardId = Guid.Empty }, CancellationToken);

        ResultAssert.Failed<PagedResponse<OrderResponse>, ValidationError>(result);
        AssertNothingWasTouched();
    }
}
