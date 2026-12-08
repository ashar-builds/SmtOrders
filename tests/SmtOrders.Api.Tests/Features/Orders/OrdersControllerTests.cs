using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class OrdersControllerTests(TestContext testContext)
{
    private readonly IOrderRepository orders = Substitute.For<IOrderRepository>();

    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly OrdersController controller = ControllerTestSetup.Prepare(new OrdersController());

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task GetAll_ReturnsStatus200WithOrders()
    {
        orders.GetAllWithBoardsAndComponentsAsync(CancellationToken).Returns(new List<Order> { TestData.NewOrder("A"), TestData.NewOrder("B") });

        var actionResult = await controller.GetAll(new GetOrdersHandler(orders, NullLogger<GetOrdersHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.HasCount(2, ControllerTestSetup.ValueOf<IReadOnlyList<OrderResponse>>(actionResult.Result));
    }

    [TestMethod]
    public async Task GetById_ExistingOrder_ReturnsStatus200WithOrder()
    {
        var order = TestData.NewOrder("Batch");
        orders.GetWithBoardsAndComponentsAsync(order.Id, CancellationToken).Returns(order);

        var actionResult = await controller.GetById(order.Id, new GetOrderByIdHandler(orders, NullLogger<GetOrderByIdHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual("Batch", ControllerTestSetup.ValueOf<OrderResponse>(actionResult.Result).Description);
    }

    [TestMethod]
    public async Task GetById_UnknownOrder_ReturnsStatus404()
    {
        orders.GetWithBoardsAndComponentsAsync(Arg.Any<Guid>(), CancellationToken).Returns((Order?)null);

        var actionResult = await controller.GetById(Guid.CreateVersion7(), new GetOrderByIdHandler(orders, NullLogger<GetOrderByIdHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
    }

    [TestMethod]
    public async Task Create_ExistingBoards_ReturnsStatus201WithIdAndLocation()
    {
        var board = TestData.NewBoard();
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board> { board });
        var request = new CreateOrderRequest { Description = "Batch", OrderDate = DateTimeOffset.UnixEpoch, BoardIds = [board.Id] };

        var actionResult = await controller.Create(request, new CreateOrderHandler(orders, boards, NullLogger<CreateOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status201Created, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreNotEqual(Guid.Empty, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
        Assert.AreEqual(ControllerTestSetup.LocationUrl, controller.Response.Headers.Location.ToString());
    }

    [TestMethod]
    public async Task Create_UnknownBoard_ReturnsStatus404WithoutLocation()
    {
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board>());
        var request = new CreateOrderRequest { Description = "Batch", OrderDate = DateTimeOffset.UnixEpoch, BoardIds = [Guid.CreateVersion7()] };

        var actionResult = await controller.Create(request, new CreateOrderHandler(orders, boards, NullLogger<CreateOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.IsFalse(controller.Response.Headers.ContainsKey("Location"));
    }

    [TestMethod]
    public async Task Update_ExistingOrder_ReturnsStatus200WithId()
    {
        var board = TestData.NewBoard();
        var order = TestData.NewOrder("Order", board);
        orders.GetWithBoardsAsync(order.Id, CancellationToken).Returns(order);
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board> { board });
        var request = new UpdateOrderRequest { Description = "New", OrderDate = DateTimeOffset.UnixEpoch, BoardIds = [board.Id] };

        var actionResult = await controller.Update(order.Id, request, new UpdateOrderHandler(orders, boards, NullLogger<UpdateOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual(order.Id, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
    }

    [TestMethod]
    public async Task Update_UnknownOrder_ReturnsStatus404()
    {
        orders.GetWithBoardsAsync(Arg.Any<Guid>(), CancellationToken).Returns((Order?)null);
        var request = new UpdateOrderRequest { Description = "New", OrderDate = DateTimeOffset.UnixEpoch, BoardIds = [Guid.CreateVersion7()] };

        var actionResult = await controller.Update(Guid.CreateVersion7(), request, new UpdateOrderHandler(orders, boards, NullLogger<UpdateOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
    }

    [TestMethod]
    public async Task Delete_ExistingOrder_ReturnsStatus204EvenWithBoards()
    {
        var order = TestData.NewOrder("Order", TestData.NewBoard());
        orders.FindAsync(order.Id, CancellationToken).Returns(order);

        var actionResult = await controller.Delete(order.Id, new DeleteOrderHandler(orders, NullLogger<DeleteOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status204NoContent, ControllerTestSetup.StatusOf(actionResult));
    }

    [TestMethod]
    public async Task Delete_UnknownOrder_ReturnsStatus404()
    {
        orders.FindAsync(Arg.Any<Guid>(), CancellationToken).Returns((Order?)null);

        var actionResult = await controller.Delete(Guid.CreateVersion7(), new DeleteOrderHandler(orders, NullLogger<DeleteOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult));
    }
}
