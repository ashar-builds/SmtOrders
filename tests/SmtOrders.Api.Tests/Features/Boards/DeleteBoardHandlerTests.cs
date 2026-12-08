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

    private Board Existing(bool inUse)
    {
        var board = TestData.NewBoard();
        repository.FindAsync(board.Id, CancellationToken).Returns(board);
        repository.IsUsedByAnOrderAsync(board.Id, CancellationToken).Returns(inUse);
        return board;
    }

    private FakeLogRecord Outcome() =>
        Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));

    [TestMethod]
    public async Task HandleAsync_UnusedBoard_RemovesSavesAndLogs()
    {
        var board = Existing(inUse: false);

        var result = await new DeleteBoardHandler(repository, logger).HandleAsync(board.Id, CancellationToken);

        Assert.AreEqual(Unit.Value, ResultAssert.Succeeded(result));
        repository.Received(1).Remove(board);
        await repository.Received(1).SaveChangesAsync(CancellationToken);
        Assert.AreEqual(LogLevel.Information, Outcome().Level);
    }

    [TestMethod]
    public async Task HandleAsync_BoardInUse_ReturnsAConflictThatListsNothing()
    {
        var board = Existing(inUse: true);

        var result = await new DeleteBoardHandler(repository, logger).HandleAsync(board.Id, CancellationToken);

        var error = ResultAssert.Failed<Unit, ConflictError>(result);
        Assert.AreEqual("The board cannot be deleted because it is used by orders.", error.Title);
        Assert.IsEmpty(error.Reasons);
        repository.DidNotReceive().Remove(Arg.Any<Board>());
        Assert.AreEqual(LogLevel.Warning, Outcome().Level);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownBoard_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();

        var result = await new DeleteBoardHandler(repository, logger).HandleAsync(id, CancellationToken);

        Assert.Contains(id.ToString(), ResultAssert.Failed<Unit, NotFoundError>(result).Title);
        repository.DidNotReceive().Remove(Arg.Any<Board>());
    }
}
