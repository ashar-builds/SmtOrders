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
    public async Task GetAll_ReturnsStatus200WithThePage()
    {
        var page = new PagedResponse<OrderResponse>([new OrderResponse(Guid.CreateVersion7(), "one", DateTimeOffset.UnixEpoch, 1)], 1, 1, 20);
        orders.GetPageAsync(Arg.Any<OrderQuery>(), CancellationToken).Returns(page);

        var actionResult = await controller.GetAll(new OrderQuery(), new GetOrdersHandler(orders, NullLogger<GetOrdersHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreSame(page, ControllerTestSetup.ValueOf<PagedResponse<OrderResponse>>(actionResult.Result));
    }

    [TestMethod]
    public async Task GetById_ReturnsStatus200Or404()
    {
        var item = new OrderResponse(Guid.CreateVersion7(), "one", DateTimeOffset.UnixEpoch, 1);
        orders.GetSummaryAsync(item.Id, CancellationToken).Returns(item);

        var found = await controller.GetById(item.Id, new GetOrderByIdHandler(orders, NullLogger<GetOrderByIdHandler>.Instance), CancellationToken);
        var unknown = await controller.GetById(Guid.CreateVersion7(), new GetOrderByIdHandler(orders, NullLogger<GetOrderByIdHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(found.Result));
        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(unknown.Result));
    }

    [TestMethod]
    public async Task Create_ReturnsStatus201WithIdAndLocation()
    {
        var part = TestData.NewBoard();
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board> { part });
        var request = new CreateOrderRequest { Description = "New", OrderDate = DateTimeOffset.UnixEpoch, BoardIds = [part.Id] };

        var actionResult = await controller.Create(request, new CreateOrderHandler(orders, boards, NullLogger<CreateOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status201Created, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreNotEqual(Guid.Empty, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
        Assert.AreEqual(ControllerTestSetup.LocationUrl, controller.Response.Headers.Location.ToString());
    }

    [TestMethod]
    public async Task Update_ReturnsStatus200Or404()
    {
        var order = TestData.NewOrder();
        orders.FindAsync(order.Id, CancellationToken).Returns(order);
        boards.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Board>());
        orders.CountBoardsAsync(order.Id, CancellationToken).Returns(1);
        var request = new UpdateOrderRequest { Description = "New", OrderDate = DateTimeOffset.UnixEpoch };

        var updated = await controller.Update(order.Id, request, new UpdateOrderHandler(orders, boards, NullLogger<UpdateOrderHandler>.Instance), CancellationToken);
        var unknown = await controller.Update(Guid.CreateVersion7(), request, new UpdateOrderHandler(orders, boards, NullLogger<UpdateOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(updated.Result));
        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(unknown.Result));
    }

    [TestMethod]
    public async Task Delete_ReturnsStatus204Or404()
    {
        var order = TestData.NewOrder();
        orders.FindAsync(order.Id, CancellationToken).Returns(order);

        var deleted = await controller.Delete(order.Id, new DeleteOrderHandler(orders, NullLogger<DeleteOrderHandler>.Instance), CancellationToken);
        var unknown = await controller.Delete(Guid.CreateVersion7(), new DeleteOrderHandler(orders, NullLogger<DeleteOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status204NoContent, ControllerTestSetup.StatusOf(deleted));
        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(unknown));
    }
}
