using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class BoardsControllerTests(TestContext testContext)
{
    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();

    private readonly BoardsController controller = ControllerTestSetup.Prepare(new BoardsController());

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task GetAll_WithOrderFilter_ReturnsStatus200WithBoards()
    {
        var orderId = Guid.CreateVersion7();
        boards.GetAllDetailsAsync(orderId, CancellationToken).Returns(new List<Board> { TestData.NewBoard(orderId) });

        var actionResult = await controller.GetAll(orderId, new GetBoardsHandler(boards), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.ContainsSingle(ControllerTestSetup.ValueOf<IReadOnlyList<BoardResponse>>(actionResult.Result));
    }

    [TestMethod]
    public async Task GetById_ExistingBoard_ReturnsStatus200WithBoard()
    {
        var board = TestData.NewBoard(Guid.CreateVersion7(), "Main");
        boards.GetDetailsAsync(board.Id, CancellationToken).Returns(board);

        var actionResult = await controller.GetById(board.Id, new GetBoardByIdHandler(boards), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual("Main", ControllerTestSetup.ValueOf<BoardResponse>(actionResult.Result).Description);
    }

    [TestMethod]
    public async Task GetById_UnknownBoard_ReturnsStatus404()
    {
        boards.GetDetailsAsync(Arg.Any<Guid>(), CancellationToken).Returns((Board?)null);

        var actionResult = await controller.GetById(Guid.CreateVersion7(), new GetBoardByIdHandler(boards), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
    }

    [TestMethod]
    public async Task Create_ExistingOrder_ReturnsStatus201WithIdAndLocation()
    {
        var orderId = Guid.CreateVersion7();
        orders.ExistsAsync(orderId, CancellationToken).Returns(true);
        var request = new CreateBoardRequest { OrderId = orderId, Description = "Main", Length = 10m, Width = 5m };

        var actionResult = await controller.Create(request, new CreateBoardHandler(boards, orders, NullLogger<CreateBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status201Created, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreNotEqual(Guid.Empty, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
        Assert.AreEqual(ControllerTestSetup.LocationUrl, controller.Response.Headers.Location.ToString());
    }

    [TestMethod]
    public async Task Create_UnknownOrder_ReturnsStatus404()
    {
        orders.ExistsAsync(Arg.Any<Guid>(), CancellationToken).Returns(false);
        var request = new CreateBoardRequest { OrderId = Guid.CreateVersion7(), Description = "Main", Length = 10m, Width = 5m };

        var actionResult = await controller.Create(request, new CreateBoardHandler(boards, orders, NullLogger<CreateBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.IsFalse(controller.Response.Headers.ContainsKey("Location"));
    }

    [TestMethod]
    public async Task Update_ExistingBoard_ReturnsStatus200WithId()
    {
        var board = TestData.NewBoard(Guid.CreateVersion7());
        boards.FindAsync(board.Id, CancellationToken).Returns(board);
        var request = new UpdateBoardRequest { Description = "New", Length = 10m, Width = 5m };

        var actionResult = await controller.Update(board.Id, request, new UpdateBoardHandler(boards, NullLogger<UpdateBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual(board.Id, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
    }

    [TestMethod]
    public async Task Update_UnknownBoard_ReturnsStatus404()
    {
        boards.FindAsync(Arg.Any<Guid>(), CancellationToken).Returns((Board?)null);
        var request = new UpdateBoardRequest { Description = "New", Length = 10m, Width = 5m };

        var actionResult = await controller.Update(Guid.CreateVersion7(), request, new UpdateBoardHandler(boards, NullLogger<UpdateBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
    }

    [TestMethod]
    public async Task Delete_BoardWithoutComponents_ReturnsStatus204()
    {
        var board = TestData.NewBoard(Guid.CreateVersion7());
        boards.GetWithComponentsAsync(board.Id, CancellationToken).Returns(board);

        var actionResult = await controller.Delete(board.Id, new DeleteBoardHandler(boards, NullLogger<DeleteBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status204NoContent, ControllerTestSetup.StatusOf(actionResult));
    }

    [TestMethod]
    public async Task Delete_BoardWithComponents_ReturnsStatus409()
    {
        var board = TestData.NewBoard(Guid.CreateVersion7());
        board.Components.Add(TestData.NewComponent(board.Id));
        boards.GetWithComponentsAsync(board.Id, CancellationToken).Returns(board);

        var actionResult = await controller.Delete(board.Id, new DeleteBoardHandler(boards, NullLogger<DeleteBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status409Conflict, ControllerTestSetup.StatusOf(actionResult));
    }

    [TestMethod]
    public async Task Delete_UnknownBoard_ReturnsStatus404()
    {
        boards.GetWithComponentsAsync(Arg.Any<Guid>(), CancellationToken).Returns((Board?)null);

        var actionResult = await controller.Delete(Guid.CreateVersion7(), new DeleteBoardHandler(boards, NullLogger<DeleteBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult));
    }
}
