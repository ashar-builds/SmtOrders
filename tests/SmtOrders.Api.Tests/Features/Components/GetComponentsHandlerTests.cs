using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class GetComponentsHandlerTests(TestContext testContext)
{
    private readonly IComponentRepository repository = Substitute.For<IComponentRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_WithoutFilter_ReturnsAllComponentsInRepositoryOrder()
    {
        repository.GetAllAsync(null, CancellationToken)
            .Returns(new List<Component> { TestData.NewComponent("First"), TestData.NewComponent("Second") });

        var result = await new GetComponentsHandler(repository, NullLogger<GetComponentsHandler>.Instance).HandleAsync(null, CancellationToken);

        var responses = ResultAssert.Succeeded(result);
        Assert.HasCount(2, responses);
        Assert.AreEqual("First", responses[0].Description);
        Assert.AreEqual("Second", responses[1].Description);
    }

    [TestMethod]
    public async Task HandleAsync_WithBoardFilter_PassesTheBoardIdToTheRepository()
    {
        var boardId = Guid.CreateVersion7();
        repository.GetAllAsync(boardId, CancellationToken).Returns(new List<Component> { TestData.NewComponent() });

        var result = await new GetComponentsHandler(repository, NullLogger<GetComponentsHandler>.Instance).HandleAsync(boardId, CancellationToken);

        Assert.ContainsSingle(ResultAssert.Succeeded(result));
        await repository.Received(1).GetAllAsync(boardId, CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_NoComponents_ReturnsEmptyList()
    {
        repository.GetAllAsync(Arg.Any<Guid?>(), CancellationToken).Returns(new List<Component>());

        var result = await new GetComponentsHandler(repository, NullLogger<GetComponentsHandler>.Instance).HandleAsync(null, CancellationToken);

        Assert.IsEmpty(ResultAssert.Succeeded(result));
    }
}
