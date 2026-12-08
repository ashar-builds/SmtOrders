using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class DeleteBoardHandlerTests(TestContext testContext)
{
    private readonly IBoardRepository repository = Substitute.For<IBoardRepository>();

    private readonly FakeLogger<DeleteBoardHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_BoardNoOrderUses_RemovesSavesAndLogs()
    {
        var board = TestData.NewBoard("Board", TestData.NewComponent());
        repository.GetWithOrdersAsync(board.Id, CancellationToken).Returns(board);

        var result = await new DeleteBoardHandler(repository, logger).HandleAsync(board.Id, CancellationToken);

        Assert.AreEqual(Unit.Value, ResultAssert.Succeeded(result));
        repository.Received(1).Remove(board);
        await repository.Received(1).SaveChangesAsync(CancellationToken);
        Assert.AreEqual(LogLevel.Information, Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information)).Level);
    }

    [TestMethod]
    public async Task HandleAsync_BoardUsedByOrders_ReturnsConflictListingEachOrder()
    {
        var board = TestData.NewBoard();
        var january = TestData.NewOrder("January batch", board);
        var february = TestData.NewOrder("February batch", board);
        repository.GetWithOrdersAsync(board.Id, CancellationToken).Returns(board);

        var result = await new DeleteBoardHandler(repository, logger).HandleAsync(board.Id, CancellationToken);

        var error = ResultAssert.Failed<Unit, ConflictError>(result);
        Assert.Contains("cannot be deleted", error.Title);
        Assert.HasCount(2, error.Reasons);
        Assert.Contains(january.Id.ToString(), error.Reasons[0]);
        Assert.Contains("January batch", error.Reasons[0]);
        Assert.Contains(february.Id.ToString(), error.Reasons[1]);
        Assert.Contains("February batch", error.Reasons[1]);
    }

    [TestMethod]
    public async Task HandleAsync_BoardUsedByOrders_DoesNotRemoveOrSaveAndLogsWarning()
    {
        var board = TestData.NewBoard();
        TestData.NewOrder("Order", board);
        repository.GetWithOrdersAsync(board.Id, CancellationToken).Returns(board);

        await new DeleteBoardHandler(repository, logger).HandleAsync(board.Id, CancellationToken);

        repository.DidNotReceive().Remove(Arg.Any<Board>());
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));
        Assert.AreEqual(LogLevel.Warning, record.Level);
        Assert.Contains(board.Id.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownBoard_ReturnsNotFoundAndDoesNothing()
    {
        var id = Guid.CreateVersion7();
        repository.GetWithOrdersAsync(id, CancellationToken).Returns((Board?)null);

        var result = await new DeleteBoardHandler(repository, logger).HandleAsync(id, CancellationToken);

        var error = ResultAssert.Failed<Unit, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
        repository.DidNotReceive().Remove(Arg.Any<Board>());
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
