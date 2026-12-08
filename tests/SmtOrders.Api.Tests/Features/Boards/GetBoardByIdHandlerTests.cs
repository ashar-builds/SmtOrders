using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class GetBoardByIdHandlerTests(TestContext testContext)
{
    private readonly IBoardRepository repository = Substitute.For<IBoardRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingBoard_ReturnsBoardWithComponents()
    {
        var board = TestData.NewBoard("Main board", TestData.NewComponent("Capacitor", 3));
        repository.GetDetailsAsync(board.Id, CancellationToken).Returns(board);

        var result = await new GetBoardByIdHandler(repository, NullLogger<GetBoardByIdHandler>.Instance).HandleAsync(board.Id, CancellationToken);

        var response = ResultAssert.Succeeded(result);
        Assert.AreEqual(board.Id, response.Id);
        Assert.AreEqual("Main board", response.Description);
        Assert.AreEqual(100.5m, response.Length);
        Assert.AreEqual(50.25m, response.Width);
        var component = Assert.ContainsSingle(response.Components);
        Assert.AreEqual("Capacitor", component.Description);
        Assert.AreEqual(3, component.Quantity);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownBoard_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        repository.GetDetailsAsync(id, CancellationToken).Returns((Board?)null);

        var result = await new GetBoardByIdHandler(repository, NullLogger<GetBoardByIdHandler>.Instance).HandleAsync(id, CancellationToken);

        var error = ResultAssert.Failed<BoardResponse, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
    }
}
