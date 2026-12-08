using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class UpdateBoardHandlerTests(TestContext testContext)
{
    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();
    private readonly IComponentRepository components = Substitute.For<IComponentRepository>();
    private readonly FakeLogger<UpdateBoardHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    private UpdateBoardHandler Handler => new(boards, components, logger);

    private static UpdateBoardRequest Request(Guid[]? add = null, Guid[]? remove = null) =>
        new() { Description = "New", Length = 20m, Width = 10m, AddComponentIds = add ?? [], RemoveComponentIds = remove ?? [] };

    private Board Existing(int total, params Component[] links)
    {
        var board = TestData.NewBoard("Old");
        boards.FindAsync(board.Id, CancellationToken).Returns(board);
        boards.CountComponentsAsync(board.Id, CancellationToken).Returns(total);
        boards.When(repository => repository.LoadComponentsAsync(board, Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken))
            .Do(_ =>
            {
                foreach (var link in links)
                {
                    board.Components.Add(link);
                }
            });
        return board;
    }

    private void Found(params Component[] found) =>
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(found.ToList());

    [TestMethod]
    public async Task HandleAsync_AddsRemovesAndSaves()
    {
        var removed = TestData.NewComponent("removed");
        var added = TestData.NewComponent("added");
        var board = Existing(total: 3, removed);
        Found(added);

        var result = await Handler.HandleAsync(board.Id, Request([added.Id], [removed.Id]), CancellationToken);

        Assert.AreEqual(board.Id, ResultAssert.Succeeded(result).Id);
        Assert.AreSame(added, Assert.ContainsSingle(board.Components));
        Assert.AreEqual("New", board.Description);
        await boards.Received(1).LoadComponentsAsync(board, Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Count == 2), CancellationToken);
        await boards.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_RemovingTheLastComponent_IsRejectedAndNothingIsSaved()
    {
        var only = TestData.NewComponent("only");
        var board = Existing(total: 1, only);
        Found();

        var result = await Handler.HandleAsync(board.Id, Request(remove: [only.Id]), CancellationToken);

        var error = ResultAssert.Failed<IdResponse, ValidationError>(result);
        Assert.AreEqual("A board needs at least one component.", Assert.ContainsSingle(error.Reasons));
        await boards.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.AreEqual("Old", board.Description);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownComponentToAdd_ReturnsNotFoundAndSavesNothing()
    {
        var missing = Guid.CreateVersion7();
        var board = Existing(total: 1);
        Found();

        var result = await Handler.HandleAsync(board.Id, Request([missing]), CancellationToken);

        Assert.Contains(missing.ToString(), ResultAssert.Failed<IdResponse, NotFoundError>(result).Title);
        await boards.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task HandleAsync_UnknownBoard_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();

        var result = await Handler.HandleAsync(id, Request(), CancellationToken);

        Assert.Contains(id.ToString(), ResultAssert.Failed<IdResponse, NotFoundError>(result).Title);
        Assert.AreEqual(LogLevel.Warning, logger.Collector.GetSnapshot()[^1].Level);
    }
}
