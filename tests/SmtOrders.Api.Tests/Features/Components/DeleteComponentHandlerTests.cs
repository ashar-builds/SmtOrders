using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class DeleteComponentHandlerTests(TestContext testContext)
{
    private readonly IComponentRepository repository = Substitute.For<IComponentRepository>();
    private readonly FakeLogger<DeleteComponentHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    private Component Existing(bool inUse)
    {
        var component = TestData.NewComponent();
        repository.FindAsync(component.Id, CancellationToken).Returns(component);
        repository.IsUsedByABoardAsync(component.Id, CancellationToken).Returns(inUse);
        return component;
    }

    private FakeLogRecord Outcome() =>
        Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));

    [TestMethod]
    public async Task HandleAsync_UnusedComponent_RemovesSavesAndLogs()
    {
        var component = Existing(inUse: false);

        var result = await new DeleteComponentHandler(repository, logger).HandleAsync(component.Id, CancellationToken);

        Assert.AreEqual(Unit.Value, ResultAssert.Succeeded(result));
        repository.Received(1).Remove(component);
        await repository.Received(1).SaveChangesAsync(CancellationToken);
        Assert.AreEqual(LogLevel.Information, Outcome().Level);
    }

    [TestMethod]
    public async Task HandleAsync_ComponentInUse_ReturnsAConflictThatListsNothing()
    {
        var component = Existing(inUse: true);

        var result = await new DeleteComponentHandler(repository, logger).HandleAsync(component.Id, CancellationToken);

        var error = ResultAssert.Failed<Unit, ConflictError>(result);
        Assert.AreEqual("The component cannot be deleted because it is used by boards.", error.Title);
        Assert.IsEmpty(error.Reasons);
        repository.DidNotReceive().Remove(Arg.Any<Component>());
        Assert.AreEqual(LogLevel.Warning, Outcome().Level);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownComponent_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();

        var result = await new DeleteComponentHandler(repository, logger).HandleAsync(id, CancellationToken);

        Assert.Contains(id.ToString(), ResultAssert.Failed<Unit, NotFoundError>(result).Title);
        repository.DidNotReceive().Remove(Arg.Any<Component>());
    }
}
