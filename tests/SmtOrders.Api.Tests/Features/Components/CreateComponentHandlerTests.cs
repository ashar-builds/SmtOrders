using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class CreateComponentHandlerTests(TestContext testContext)
{
    private readonly IComponentRepository components = Substitute.For<IComponentRepository>();

    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly FakeLogger<CreateComponentHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingBoard_AddsComponentSavesAndReturnsItsId()
    {
        var boardId = Guid.CreateVersion7();
        boards.ExistsAsync(boardId, CancellationToken).Returns(true);
        Component? added = null;
        components.When(repo => repo.Add(Arg.Any<Component>())).Do(call => added = call.Arg<Component>());
        var request = new CreateComponentRequest { BoardId = boardId, Description = "Resistor 10k", Quantity = 25 };

        var result = await new CreateComponentHandler(components, boards, logger).HandleAsync(request, CancellationToken);

        var response = ResultAssert.Succeeded(result);
        Assert.IsNotNull(added);
        Assert.AreEqual(added.Id, response.Id);
        Assert.AreEqual(boardId, added.BoardId);
        Assert.AreEqual("Resistor 10k", added.Description);
        Assert.AreEqual(25, added.Quantity);
        Assert.AreEqual(7, response.Id.Version);
        await components.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ExistingBoard_LogsCreationWithBothIds()
    {
        var boardId = Guid.CreateVersion7();
        boards.ExistsAsync(boardId, CancellationToken).Returns(true);
        var request = new CreateComponentRequest { BoardId = boardId, Description = "Resistor", Quantity = 1 };

        var result = await new CreateComponentHandler(components, boards, logger).HandleAsync(request, CancellationToken);

        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(ResultAssert.Succeeded(result).Id.ToString(), record.Message);
        Assert.Contains(boardId.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownBoard_ReturnsNotFoundAndDoesNotAddOrSave()
    {
        var boardId = Guid.CreateVersion7();
        boards.ExistsAsync(boardId, CancellationToken).Returns(false);
        var request = new CreateComponentRequest { BoardId = boardId, Description = "Resistor", Quantity = 1 };

        var result = await new CreateComponentHandler(components, boards, logger).HandleAsync(request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, NotFoundError>(result);
        Assert.Contains(boardId.ToString(), error.Title);
        Assert.Contains("Board", error.Title);
        components.DidNotReceive().Add(Arg.Any<Component>());
        await components.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
