using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class BoardsControllerTests(TestContext testContext)
{
    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly IComponentRepository components = Substitute.For<IComponentRepository>();

    private readonly BoardsController controller = ControllerTestSetup.Prepare(new BoardsController());

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task GetAll_WithOrderFilter_ReturnsStatus200WithBoards()
    {
        var orderId = Guid.CreateVersion7();
        boards.GetAllDetailsAsync(orderId, CancellationToken).Returns(new List<Board> { TestData.NewBoard() });

        var actionResult = await controller.GetAll(orderId, new GetBoardsHandler(boards, NullLogger<GetBoardsHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.ContainsSingle(ControllerTestSetup.ValueOf<IReadOnlyList<BoardResponse>>(actionResult.Result));
    }

    [TestMethod]
    public async Task GetById_ExistingBoard_ReturnsStatus200WithBoard()
    {
        var board = TestData.NewBoard("Main");
        boards.GetDetailsAsync(board.Id, CancellationToken).Returns(board);

        var actionResult = await controller.GetById(board.Id, new GetBoardByIdHandler(boards, NullLogger<GetBoardByIdHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual("Main", ControllerTestSetup.ValueOf<BoardResponse>(actionResult.Result).Description);
    }

    [TestMethod]
    public async Task GetById_UnknownBoard_ReturnsStatus404()
    {
        boards.GetDetailsAsync(Arg.Any<Guid>(), CancellationToken).Returns((Board?)null);

        var actionResult = await controller.GetById(Guid.CreateVersion7(), new GetBoardByIdHandler(boards, NullLogger<GetBoardByIdHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
    }

    [TestMethod]
    public async Task Create_ExistingComponents_ReturnsStatus201WithIdAndLocation()
    {
        var component = TestData.NewComponent();
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component> { component });
        var request = new CreateBoardRequest { Description = "Main", Length = 10m, Width = 5m, ComponentIds = [component.Id] };

        var actionResult = await controller.Create(request, new CreateBoardHandler(boards, components, NullLogger<CreateBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status201Created, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreNotEqual(Guid.Empty, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
        Assert.AreEqual(ControllerTestSetup.LocationUrl, controller.Response.Headers.Location.ToString());
    }

    [TestMethod]
    public async Task Create_UnknownComponent_ReturnsStatus404WithoutLocation()
    {
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component>());
        var request = new CreateBoardRequest { Description = "Main", Length = 10m, Width = 5m, ComponentIds = [Guid.CreateVersion7()] };

        var actionResult = await controller.Create(request, new CreateBoardHandler(boards, components, NullLogger<CreateBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.IsFalse(controller.Response.Headers.ContainsKey("Location"));
    }

    [TestMethod]
    public async Task Update_ExistingBoard_ReturnsStatus200WithId()
    {
        var component = TestData.NewComponent();
        var board = TestData.NewBoard("Board", component);
        boards.GetWithComponentsAsync(board.Id, CancellationToken).Returns(board);
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component> { component });
        var request = new UpdateBoardRequest { Description = "New", Length = 10m, Width = 5m, ComponentIds = [component.Id] };

        var actionResult = await controller.Update(board.Id, request, new UpdateBoardHandler(boards, components, NullLogger<UpdateBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual(board.Id, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
    }

    [TestMethod]
    public async Task Update_UnknownBoard_ReturnsStatus404()
    {
        boards.GetWithComponentsAsync(Arg.Any<Guid>(), CancellationToken).Returns((Board?)null);
        var request = new UpdateBoardRequest { Description = "New", Length = 10m, Width = 5m, ComponentIds = [Guid.CreateVersion7()] };

        var actionResult = await controller.Update(Guid.CreateVersion7(), request, new UpdateBoardHandler(boards, components, NullLogger<UpdateBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
    }

    [TestMethod]
    public async Task Delete_BoardNoOrderUses_ReturnsStatus204()
    {
        var board = TestData.NewBoard();
        boards.GetWithOrdersAsync(board.Id, CancellationToken).Returns(board);

        var actionResult = await controller.Delete(board.Id, new DeleteBoardHandler(boards, NullLogger<DeleteBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status204NoContent, ControllerTestSetup.StatusOf(actionResult));
    }

    [TestMethod]
    public async Task Delete_BoardUsedByAnOrder_ReturnsStatus409()
    {
        var board = TestData.NewBoard();
        TestData.NewOrder("Order", board);
        boards.GetWithOrdersAsync(board.Id, CancellationToken).Returns(board);

        var actionResult = await controller.Delete(board.Id, new DeleteBoardHandler(boards, NullLogger<DeleteBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status409Conflict, ControllerTestSetup.StatusOf(actionResult));
    }

    [TestMethod]
    public async Task Delete_UnknownBoard_ReturnsStatus404()
    {
        boards.GetWithOrdersAsync(Arg.Any<Guid>(), CancellationToken).Returns((Board?)null);

        var actionResult = await controller.Delete(Guid.CreateVersion7(), new DeleteBoardHandler(boards, NullLogger<DeleteBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult));
    }
}
