using NSubstitute;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class GetBoardByIdHandlerTests(TestContext testContext)
{
    private readonly IBoardRepository repository = Substitute.For<IBoardRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingBoard_ReturnsBoardWithComponents()
    {
        var orderId = Guid.CreateVersion7();
        var board = TestData.NewBoard(orderId, "Main board");
        board.Components.Add(TestData.NewComponent(board.Id, "Capacitor", 3));
        repository.GetDetailsAsync(board.Id, CancellationToken).Returns(board);

        var result = await new GetBoardByIdHandler(repository).HandleAsync(board.Id, CancellationToken);

        var response = ResultAssert.Succeeded(result);
        Assert.AreEqual(board.Id, response.Id);
        Assert.AreEqual(orderId, response.OrderId);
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

        var result = await new GetBoardByIdHandler(repository).HandleAsync(id, CancellationToken);

        var error = ResultAssert.Failed<BoardResponse, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
    }
}
