using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class OrderInputValidationTests(TestContext testContext)
{
    private static readonly DateTimeOffset Date = DateTimeOffset.UnixEpoch;

    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();

    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    private CreateOrderHandler CreateHandler() => new(orders, boards, NullLogger<CreateOrderHandler>.Instance);

    private UpdateOrderHandler UpdateHandler() => new(orders, boards, NullLogger<UpdateOrderHandler>.Instance);

    [TestMethod]
    public async Task Create_NullRequest_ReturnsValidationErrorAndTouchesNothing()
    {
        var result = await CreateHandler().HandleAsync(null!, CancellationToken);

        Assert.Contains("required", Assert.ContainsSingle(ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons));
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Create_BlankDescriptionAndNoBoards_ReturnsEveryReasonAndTouchesNothing()
    {
        var request = new CreateOrderRequest { Description = " ", OrderDate = Date, BoardIds = [] };

        var result = await CreateHandler().HandleAsync(request, CancellationToken);

        Assert.HasCount(2, ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons);
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Create_EmptyIdInSelection_ReturnsValidationErrorBeforeAnyLookup()
    {
        var request = new CreateOrderRequest { Description = "Batch", OrderDate = Date, BoardIds = [Guid.Empty] };

        var result = await CreateHandler().HandleAsync(request, CancellationToken);

        Assert.Contains("empty id", Assert.ContainsSingle(ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons));
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Create_DuplicateIdsInSelection_ReturnsValidationErrorBeforeAnyLookup()
    {
        var id = Guid.CreateVersion7();
        var request = new CreateOrderRequest { Description = "Batch", OrderDate = Date, BoardIds = [id, id] };

        var result = await CreateHandler().HandleAsync(request, CancellationToken);

        Assert.Contains("duplicate", Assert.ContainsSingle(ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons));
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Update_EmptyIdAndInvalidRequest_ReportsBothProblemsAndTouchesNothing()
    {
        var request = new UpdateOrderRequest { Description = "", OrderDate = Date, BoardIds = [Guid.CreateVersion7()] };

        var result = await UpdateHandler().HandleAsync(Guid.Empty, request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, ValidationError>(result);
        Assert.HasCount(2, error.Reasons);
        Assert.Contains("id", error.Reasons[0]);
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Update_NullRequest_ReturnsValidationError()
    {
        var result = await UpdateHandler().HandleAsync(Guid.CreateVersion7(), null!, CancellationToken);

        ResultAssert.Failed<IdResponse, ValidationError>(result);
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Update_EmptySelection_ReturnsValidationErrorAndTouchesNothing()
    {
        var request = new UpdateOrderRequest { Description = "Batch", OrderDate = Date, BoardIds = [] };

        var result = await UpdateHandler().HandleAsync(Guid.CreateVersion7(), request, CancellationToken);

        Assert.Contains("at least one", Assert.ContainsSingle(ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons));
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task GetById_EmptyId_ReturnsValidationErrorAndTouchesNothing()
    {
        var result = await new GetOrderByIdHandler(orders, NullLogger<GetOrderByIdHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        ResultAssert.Failed<OrderResponse, ValidationError>(result);
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Delete_EmptyId_ReturnsValidationErrorAndTouchesNothing()
    {
        var result = await new DeleteOrderHandler(orders, NullLogger<DeleteOrderHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        ResultAssert.Failed<Unit, ValidationError>(result);
        AssertNothingTouched();
    }

    private void AssertNothingTouched()
    {
        Assert.IsEmpty(orders.ReceivedCalls());
        Assert.IsEmpty(boards.ReceivedCalls());
    }
}
