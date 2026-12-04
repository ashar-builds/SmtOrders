using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class DeleteBoardHandlerTests(TestContext testContext)
{
    private readonly IBoardRepository repository = Substitute.For<IBoardRepository>();

    private readonly FakeLogger<DeleteBoardHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_BoardWithoutComponents_RemovesSavesAndLogs()
    {
        var board = TestData.NewBoard(Guid.CreateVersion7());
        repository.GetWithComponentsAsync(board.Id, CancellationToken).Returns(board);

        var result = await new DeleteBoardHandler(repository, logger).HandleAsync(board.Id, CancellationToken);

        Assert.AreEqual(Unit.Value, ResultAssert.Succeeded(result));
        repository.Received(1).Remove(board);
        await repository.Received(1).SaveChangesAsync(CancellationToken);
        Assert.AreEqual(LogLevel.Information, Assert.ContainsSingle(logger.Collector.GetSnapshot()).Level);
    }

    [TestMethod]
    public async Task HandleAsync_BoardWithComponents_ReturnsConflictListingEachComponent()
    {
        var board = TestData.NewBoard(Guid.CreateVersion7());
        var resistor = TestData.NewComponent(board.Id, "Resistor", 5);
        var diode = TestData.NewComponent(board.Id, "Diode", 2);
        board.Components.Add(resistor);
        board.Components.Add(diode);
        repository.GetWithComponentsAsync(board.Id, CancellationToken).Returns(board);

        var result = await new DeleteBoardHandler(repository, logger).HandleAsync(board.Id, CancellationToken);

        var error = ResultAssert.Failed<Unit, ConflictError>(result);
        Assert.Contains("cannot be deleted", error.Title);
        Assert.HasCount(2, error.Reasons);
        Assert.Contains(resistor.Id.ToString(), error.Reasons[0]);
        Assert.Contains("Resistor", error.Reasons[0]);
        Assert.Contains("quantity 5", error.Reasons[0]);
        Assert.Contains(diode.Id.ToString(), error.Reasons[1]);
    }

    [TestMethod]
    public async Task HandleAsync_BoardWithComponents_DoesNotRemoveOrSaveAndLogsWarning()
    {
        var board = TestData.NewBoard(Guid.CreateVersion7());
        board.Components.Add(TestData.NewComponent(board.Id));
        repository.GetWithComponentsAsync(board.Id, CancellationToken).Returns(board);

        await new DeleteBoardHandler(repository, logger).HandleAsync(board.Id, CancellationToken);

        repository.DidNotReceive().Remove(Arg.Any<Board>());
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual(LogLevel.Warning, record.Level);
        Assert.Contains(board.Id.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownBoard_ReturnsNotFoundAndDoesNothing()
    {
        var id = Guid.CreateVersion7();
        repository.GetWithComponentsAsync(id, CancellationToken).Returns((Board?)null);

        var result = await new DeleteBoardHandler(repository, logger).HandleAsync(id, CancellationToken);

        var error = ResultAssert.Failed<Unit, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
        repository.DidNotReceive().Remove(Arg.Any<Board>());
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
