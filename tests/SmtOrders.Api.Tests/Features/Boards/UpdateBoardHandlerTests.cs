using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class UpdateBoardHandlerTests(TestContext testContext)
{
    private readonly IBoardRepository repository = Substitute.For<IBoardRepository>();

    private readonly FakeLogger<UpdateBoardHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingBoard_UpdatesOwnFieldsKeepsOrderAndSaves()
    {
        var orderId = Guid.CreateVersion7();
        var board = TestData.NewBoard(orderId, "Old");
        repository.FindAsync(board.Id, CancellationToken).Returns(board);
        var request = new UpdateBoardRequest { Description = "New", Length = 200m, Width = 90.5m };

        var result = await new UpdateBoardHandler(repository, logger).HandleAsync(board.Id, request, CancellationToken);

        Assert.AreEqual(board.Id, ResultAssert.Succeeded(result).Id);
        Assert.AreEqual("New", board.Description);
        Assert.AreEqual(200m, board.Length);
        Assert.AreEqual(90.5m, board.Width);
        Assert.AreEqual(orderId, board.OrderId);
        await repository.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ExistingBoard_LogsUpdate()
    {
        var board = TestData.NewBoard(Guid.CreateVersion7());
        repository.FindAsync(board.Id, CancellationToken).Returns(board);
        var request = new UpdateBoardRequest { Description = "New", Length = 1m, Width = 1m };

        await new UpdateBoardHandler(repository, logger).HandleAsync(board.Id, request, CancellationToken);

        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(board.Id.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownBoard_ReturnsNotFoundAndDoesNotSave()
    {
        var id = Guid.CreateVersion7();
        repository.FindAsync(id, CancellationToken).Returns((Board?)null);
        var request = new UpdateBoardRequest { Description = "New", Length = 1m, Width = 1m };

        var result = await new UpdateBoardHandler(repository, logger).HandleAsync(id, request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
