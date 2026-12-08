using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class BoardInputValidationTests(TestContext testContext)
{
    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly IComponentRepository components = Substitute.For<IComponentRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    private CreateBoardHandler CreateHandler() => new(boards, components, NullLogger<CreateBoardHandler>.Instance);

    private UpdateBoardHandler UpdateHandler() => new(boards, components, NullLogger<UpdateBoardHandler>.Instance);

    [TestMethod]
    public async Task Create_NullRequest_ReturnsValidationErrorAndTouchesNothing()
    {
        var result = await CreateHandler().HandleAsync(null!, CancellationToken);

        Assert.Contains("required", Assert.ContainsSingle(ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons));
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Create_InvalidDimensionsAndNoComponents_ReturnsEveryReasonAndTouchesNothing()
    {
        var request = new CreateBoardRequest { Description = "Board", Length = 0m, Width = -1m, ComponentIds = [] };

        var result = await CreateHandler().HandleAsync(request, CancellationToken);

        Assert.HasCount(3, ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons);
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Create_EmptyIdInSelection_ReturnsValidationErrorBeforeAnyLookup()
    {
        var request = new CreateBoardRequest { Description = "Board", Length = 1m, Width = 1m, ComponentIds = [Guid.Empty] };

        var result = await CreateHandler().HandleAsync(request, CancellationToken);

        Assert.Contains("empty id", Assert.ContainsSingle(ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons));
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Create_DuplicateIdsInSelection_ReturnsValidationErrorBeforeAnyLookup()
    {
        var id = Guid.CreateVersion7();
        var request = new CreateBoardRequest { Description = "Board", Length = 1m, Width = 1m, ComponentIds = [id, id] };

        var result = await CreateHandler().HandleAsync(request, CancellationToken);

        Assert.Contains("duplicate", Assert.ContainsSingle(ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons));
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Update_EmptyIdAndInvalidRequest_ReportsBothProblemsAndTouchesNothing()
    {
        var request = new UpdateBoardRequest { Description = "", Length = 1m, Width = 1m, ComponentIds = [Guid.CreateVersion7()] };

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
        var request = new UpdateBoardRequest { Description = "Board", Length = 1m, Width = 1m, ComponentIds = [] };

        var result = await UpdateHandler().HandleAsync(Guid.CreateVersion7(), request, CancellationToken);

        Assert.Contains("at least one", Assert.ContainsSingle(ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons));
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task GetById_EmptyId_ReturnsValidationErrorAndTouchesNothing()
    {
        var result = await new GetBoardByIdHandler(boards, NullLogger<GetBoardByIdHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        ResultAssert.Failed<BoardResponse, ValidationError>(result);
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task GetAll_EmptyOrderFilter_ReturnsValidationErrorAndTouchesNothing()
    {
        var result = await new GetBoardsHandler(boards, NullLogger<GetBoardsHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        Assert.Contains("orderId", Assert.ContainsSingle(ResultAssert.Failed<IReadOnlyList<BoardResponse>, ValidationError>(result).Reasons));
        AssertNothingTouched();
    }

    [TestMethod]
    public async Task Delete_EmptyId_ReturnsValidationErrorAndTouchesNothing()
    {
        var result = await new DeleteBoardHandler(boards, NullLogger<DeleteBoardHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        ResultAssert.Failed<Unit, ValidationError>(result);
        AssertNothingTouched();
    }

    private void AssertNothingTouched()
    {
        Assert.IsEmpty(boards.ReceivedCalls());
        Assert.IsEmpty(components.ReceivedCalls());
    }
}
