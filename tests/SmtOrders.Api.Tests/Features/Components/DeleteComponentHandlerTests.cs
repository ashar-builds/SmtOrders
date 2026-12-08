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

    [TestMethod]
    public async Task HandleAsync_ComponentNoBoardUses_RemovesSavesAndLogs()
    {
        var component = TestData.NewComponent();
        repository.GetWithBoardsAsync(component.Id, CancellationToken).Returns(component);

        var result = await new DeleteComponentHandler(repository, logger).HandleAsync(component.Id, CancellationToken);

        Assert.AreEqual(Unit.Value, ResultAssert.Succeeded(result));
        repository.Received(1).Remove(component);
        await repository.Received(1).SaveChangesAsync(CancellationToken);
        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(component.Id.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_ComponentUsedByBoards_ReturnsConflictListingEachBoard()
    {
        var component = TestData.NewComponent();
        var front = TestData.NewBoard("Front panel", component);
        var rear = TestData.NewBoard("Rear panel", component);
        repository.GetWithBoardsAsync(component.Id, CancellationToken).Returns(component);

        var result = await new DeleteComponentHandler(repository, logger).HandleAsync(component.Id, CancellationToken);

        var error = ResultAssert.Failed<Unit, ConflictError>(result);
        Assert.Contains("cannot be deleted", error.Title);
        Assert.HasCount(2, error.Reasons);
        Assert.Contains(front.Id.ToString(), error.Reasons[0]);
        Assert.Contains("Front panel", error.Reasons[0]);
        Assert.Contains(rear.Id.ToString(), error.Reasons[1]);
        Assert.Contains("Rear panel", error.Reasons[1]);
    }

    [TestMethod]
    public async Task HandleAsync_ComponentUsedByBoards_DoesNotRemoveOrSaveAndLogsWarning()
    {
        var component = TestData.NewComponent();
        TestData.NewBoard("Board", component);
        repository.GetWithBoardsAsync(component.Id, CancellationToken).Returns(component);

        await new DeleteComponentHandler(repository, logger).HandleAsync(component.Id, CancellationToken);

        repository.DidNotReceive().Remove(Arg.Any<Component>());
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));
        Assert.AreEqual(LogLevel.Warning, record.Level);
        Assert.Contains(component.Id.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownComponent_ReturnsNotFoundAndDoesNothing()
    {
        var id = Guid.CreateVersion7();
        repository.GetWithBoardsAsync(id, CancellationToken).Returns((Component?)null);

        var result = await new DeleteComponentHandler(repository, logger).HandleAsync(id, CancellationToken);

        var error = ResultAssert.Failed<Unit, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
        repository.DidNotReceive().Remove(Arg.Any<Component>());
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
