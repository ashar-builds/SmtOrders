using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class ComponentInputValidationTests(TestContext testContext)
{
    private readonly IComponentRepository repository = Substitute.For<IComponentRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task Create_NullRequest_ReturnsValidationErrorAndTouchesNothing()
    {
        var result = await new CreateComponentHandler(repository, NullLogger<CreateComponentHandler>.Instance).HandleAsync(null!, CancellationToken);

        Assert.Contains("required", Assert.ContainsSingle(ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons));
        Assert.IsEmpty(repository.ReceivedCalls());
    }

    [TestMethod]
    public async Task Create_InvalidRequest_ReturnsEveryReasonAndTouchesNothing()
    {
        var request = new CreateComponentRequest { Description = "", Quantity = 0 };

        var result = await new CreateComponentHandler(repository, NullLogger<CreateComponentHandler>.Instance).HandleAsync(request, CancellationToken);

        Assert.HasCount(2, ResultAssert.Failed<IdResponse, ValidationError>(result).Reasons);
        Assert.IsEmpty(repository.ReceivedCalls());
    }

    [TestMethod]
    public async Task Update_EmptyIdAndInvalidRequest_ReportsBothProblemsAndTouchesNothing()
    {
        var request = new UpdateComponentRequest { Description = "Resistor", Quantity = -1 };

        var result = await new UpdateComponentHandler(repository, NullLogger<UpdateComponentHandler>.Instance).HandleAsync(Guid.Empty, request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, ValidationError>(result);
        Assert.HasCount(2, error.Reasons);
        Assert.IsEmpty(repository.ReceivedCalls());
    }

    [TestMethod]
    public async Task Update_NullRequest_ReturnsValidationError()
    {
        var result = await new UpdateComponentHandler(repository, NullLogger<UpdateComponentHandler>.Instance).HandleAsync(Guid.CreateVersion7(), null!, CancellationToken);

        ResultAssert.Failed<IdResponse, ValidationError>(result);
        Assert.IsEmpty(repository.ReceivedCalls());
    }

    [TestMethod]
    public async Task GetById_EmptyId_ReturnsValidationErrorAndTouchesNothing()
    {
        var result = await new GetComponentByIdHandler(repository, NullLogger<GetComponentByIdHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        Assert.Contains("empty id", Assert.ContainsSingle(ResultAssert.Failed<ComponentResponse, ValidationError>(result).Reasons));
        Assert.IsEmpty(repository.ReceivedCalls());
    }

    [TestMethod]
    public async Task GetAll_EmptyBoardFilter_ReturnsValidationErrorAndTouchesNothing()
    {
        var result = await new GetComponentsHandler(repository, NullLogger<GetComponentsHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        Assert.Contains("boardId", Assert.ContainsSingle(ResultAssert.Failed<IReadOnlyList<ComponentResponse>, ValidationError>(result).Reasons));
        Assert.IsEmpty(repository.ReceivedCalls());
    }

    [TestMethod]
    public async Task GetAll_NoFilter_IsStillAllowed()
    {
        repository.GetAllAsync(null, CancellationToken).Returns([]);

        var result = await new GetComponentsHandler(repository, NullLogger<GetComponentsHandler>.Instance).HandleAsync(null, CancellationToken);

        Assert.IsEmpty(ResultAssert.Succeeded(result));
    }

    [TestMethod]
    public async Task Delete_EmptyId_ReturnsValidationErrorAndTouchesNothing()
    {
        var result = await new DeleteComponentHandler(repository, NullLogger<DeleteComponentHandler>.Instance).HandleAsync(Guid.Empty, CancellationToken);

        ResultAssert.Failed<Unit, ValidationError>(result);
        Assert.IsEmpty(repository.ReceivedCalls());
    }
}
