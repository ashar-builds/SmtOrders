using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class UpdateBoardHandlerTests(TestContext testContext)
{
    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly IComponentRepository components = Substitute.For<IComponentRepository>();

    private readonly FakeLogger<UpdateBoardHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingBoard_UpdatesFieldsReplacesComponentsAndSaves()
    {
        var kept = TestData.NewComponent("Kept");
        var released = TestData.NewComponent("Released");
        var added = TestData.NewComponent("Added");
        var board = TestData.NewBoard("Old", kept, released);
        boards.GetWithComponentsAsync(board.Id, CancellationToken).Returns(board);
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component> { kept, added });
        var request = new UpdateBoardRequest { Description = "New", Length = 200m, Width = 90.5m, ComponentIds = [kept.Id, added.Id] };

        var result = await new UpdateBoardHandler(boards, components, logger).HandleAsync(board.Id, request, CancellationToken);

        Assert.AreEqual(board.Id, ResultAssert.Succeeded(result).Id);
        Assert.AreEqual("New", board.Description);
        Assert.AreEqual(200m, board.Length);
        Assert.AreEqual(90.5m, board.Width);
        CollectionAssert.AreEquivalent(new[] { kept, added }, board.Components.ToArray());
        await boards.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ExistingBoard_LogsUpdateWithCount()
    {
        var component = TestData.NewComponent();
        var board = TestData.NewBoard("Board", component);
        boards.GetWithComponentsAsync(board.Id, CancellationToken).Returns(board);
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component> { component });
        var request = new UpdateBoardRequest { Description = "New", Length = 1m, Width = 1m, ComponentIds = [component.Id] };

        await new UpdateBoardHandler(boards, components, logger).HandleAsync(board.Id, request, CancellationToken);

        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(board.Id.ToString(), record.Message);
        Assert.Contains("1 components", record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownBoard_ReturnsNotFoundWithoutLookingUpComponentsOrSaving()
    {
        var id = Guid.CreateVersion7();
        boards.GetWithComponentsAsync(id, CancellationToken).Returns((Board?)null);
        var request = new UpdateBoardRequest { Description = "New", Length = 1m, Width = 1m, ComponentIds = [Guid.CreateVersion7()] };

        var result = await new UpdateBoardHandler(boards, components, logger).HandleAsync(id, request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
        await components.DidNotReceive().GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>());
        await boards.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task HandleAsync_SomeComponentsUnknown_ReturnsNotFoundAndLeavesTheBoardUntouched()
    {
        var existing = TestData.NewComponent("Existing");
        var board = TestData.NewBoard("Old", existing);
        var unknown = Guid.CreateVersion7();
        boards.GetWithComponentsAsync(board.Id, CancellationToken).Returns(board);
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component>());
        var request = new UpdateBoardRequest { Description = "New", Length = 9m, Width = 9m, ComponentIds = [unknown] };

        var result = await new UpdateBoardHandler(boards, components, logger).HandleAsync(board.Id, request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, NotFoundError>(result);
        Assert.Contains(unknown.ToString(), error.Title);
        Assert.AreEqual("Old", board.Description);
        Assert.AreEqual(100.5m, board.Length);
        Assert.AreSame(existing, Assert.ContainsSingle(board.Components));
        await boards.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
