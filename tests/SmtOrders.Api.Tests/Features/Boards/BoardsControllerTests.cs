using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Boards;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class BoardsControllerTests(TestContext testContext)
{
    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly IComponentRepository components = Substitute.For<IComponentRepository>();

    private readonly BoardsController controller = ControllerTestSetup.Prepare(new BoardsController());

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task GetAll_ReturnsStatus200WithThePage()
    {
        var page = new PagedResponse<BoardResponse>([new BoardResponse(Guid.CreateVersion7(), "one", 1m, 1m, 1)], 1, 1, 20);
        boards.GetPageAsync(Arg.Any<BoardQuery>(), CancellationToken).Returns(page);

        var actionResult = await controller.GetAll(new BoardQuery(), new GetBoardsHandler(boards, NullLogger<GetBoardsHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreSame(page, ControllerTestSetup.ValueOf<PagedResponse<BoardResponse>>(actionResult.Result));
    }

    [TestMethod]
    public async Task GetById_ReturnsStatus200Or404()
    {
        var item = new BoardResponse(Guid.CreateVersion7(), "one", 1m, 1m, 1);
        boards.GetSummaryAsync(item.Id, CancellationToken).Returns(item);

        var found = await controller.GetById(item.Id, new GetBoardByIdHandler(boards, NullLogger<GetBoardByIdHandler>.Instance), CancellationToken);
        var unknown = await controller.GetById(Guid.CreateVersion7(), new GetBoardByIdHandler(boards, NullLogger<GetBoardByIdHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(found.Result));
        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(unknown.Result));
    }

    [TestMethod]
    public async Task Create_ReturnsStatus201WithIdAndLocation()
    {
        var part = TestData.NewComponent();
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component> { part });
        var request = new CreateBoardRequest { Description = "New", Length = 2m, Width = 1m, ComponentIds = [part.Id] };

        var actionResult = await controller.Create(request, new CreateBoardHandler(boards, components, NullLogger<CreateBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status201Created, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreNotEqual(Guid.Empty, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
        Assert.AreEqual(ControllerTestSetup.LocationUrl, controller.Response.Headers.Location.ToString());
    }

    [TestMethod]
    public async Task Update_ReturnsStatus200Or404()
    {
        var board = TestData.NewBoard();
        boards.FindAsync(board.Id, CancellationToken).Returns(board);
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component>());
        boards.CountComponentsAsync(board.Id, CancellationToken).Returns(1);
        var request = new UpdateBoardRequest { Description = "New", Length = 2m, Width = 1m };

        var updated = await controller.Update(board.Id, request, new UpdateBoardHandler(boards, components, NullLogger<UpdateBoardHandler>.Instance), CancellationToken);
        var unknown = await controller.Update(Guid.CreateVersion7(), request, new UpdateBoardHandler(boards, components, NullLogger<UpdateBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(updated.Result));
        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(unknown.Result));
    }

    [TestMethod]
    public async Task Delete_ReturnsStatus204Or404()
    {
        var board = TestData.NewBoard();
        boards.FindAsync(board.Id, CancellationToken).Returns(board);

        var deleted = await controller.Delete(board.Id, new DeleteBoardHandler(boards, NullLogger<DeleteBoardHandler>.Instance), CancellationToken);
        var unknown = await controller.Delete(Guid.CreateVersion7(), new DeleteBoardHandler(boards, NullLogger<DeleteBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status204NoContent, ControllerTestSetup.StatusOf(deleted));
        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(unknown));
    }

    [TestMethod]
    public async Task Delete_BoardInUse_ReturnsStatus409()
    {
        var board = TestData.NewBoard();
        boards.FindAsync(board.Id, CancellationToken).Returns(board);
        boards.IsUsedByAnOrderAsync(board.Id, CancellationToken).Returns(true);

        var actionResult = await controller.Delete(board.Id, new DeleteBoardHandler(boards, NullLogger<DeleteBoardHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status409Conflict, ControllerTestSetup.StatusOf(actionResult));
    }
}
