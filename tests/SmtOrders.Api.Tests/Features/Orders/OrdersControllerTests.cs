using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class OrdersControllerTests(TestContext testContext)
{
    private readonly IOrderRepository repository = Substitute.For<IOrderRepository>();

    private readonly OrdersController controller = ControllerTestSetup.Prepare(new OrdersController());

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task GetAll_ReturnsStatus200WithOrders()
    {
        repository.GetAllWithBoardsAndComponentsAsync(CancellationToken).Returns(new List<Order> { TestData.NewOrder("A"), TestData.NewOrder("B") });

        var actionResult = await controller.GetAll(new GetOrdersHandler(repository), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.HasCount(2, ControllerTestSetup.ValueOf<IReadOnlyList<OrderResponse>>(actionResult.Result));
    }

    [TestMethod]
    public async Task GetById_ExistingOrder_ReturnsStatus200WithOrder()
    {
        var order = TestData.NewOrder("Batch");
        repository.GetWithBoardsAndComponentsAsync(order.Id, CancellationToken).Returns(order);

        var actionResult = await controller.GetById(order.Id, new GetOrderByIdHandler(repository), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual("Batch", ControllerTestSetup.ValueOf<OrderResponse>(actionResult.Result).Description);
    }

    [TestMethod]
    public async Task GetById_UnknownOrder_ReturnsStatus404()
    {
        repository.GetWithBoardsAndComponentsAsync(Arg.Any<Guid>(), CancellationToken).Returns((Order?)null);

        var actionResult = await controller.GetById(Guid.CreateVersion7(), new GetOrderByIdHandler(repository), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
    }

    [TestMethod]
    public async Task Create_ValidRequest_ReturnsStatus201WithIdAndLocation()
    {
        var request = new CreateOrderRequest { Description = "Batch", OrderDate = DateTimeOffset.UnixEpoch };

        var actionResult = await controller.Create(request, new CreateOrderHandler(repository, NullLogger<CreateOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status201Created, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreNotEqual(Guid.Empty, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
        Assert.AreEqual(ControllerTestSetup.LocationUrl, controller.Response.Headers.Location.ToString());
    }

    [TestMethod]
    public async Task Update_ExistingOrder_ReturnsStatus200WithId()
    {
        var order = TestData.NewOrder();
        repository.FindAsync(order.Id, CancellationToken).Returns(order);
        var request = new UpdateOrderRequest { Description = "New", OrderDate = DateTimeOffset.UnixEpoch };

        var actionResult = await controller.Update(order.Id, request, new UpdateOrderHandler(repository, NullLogger<UpdateOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual(order.Id, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
    }

    [TestMethod]
    public async Task Update_UnknownOrder_ReturnsStatus404()
    {
        repository.FindAsync(Arg.Any<Guid>(), CancellationToken).Returns((Order?)null);
        var request = new UpdateOrderRequest { Description = "New", OrderDate = DateTimeOffset.UnixEpoch };

        var actionResult = await controller.Update(Guid.CreateVersion7(), request, new UpdateOrderHandler(repository, NullLogger<UpdateOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
    }

    [TestMethod]
    public async Task Delete_OrderWithoutBoards_ReturnsStatus204()
    {
        var order = TestData.NewOrder();
        repository.GetWithBoardsAsync(order.Id, CancellationToken).Returns(order);

        var actionResult = await controller.Delete(order.Id, new DeleteOrderHandler(repository, NullLogger<DeleteOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status204NoContent, ControllerTestSetup.StatusOf(actionResult));
    }

    [TestMethod]
    public async Task Delete_OrderWithBoards_ReturnsStatus409()
    {
        var order = TestData.NewOrder();
        order.Boards.Add(TestData.NewBoard(order.Id));
        repository.GetWithBoardsAsync(order.Id, CancellationToken).Returns(order);

        var actionResult = await controller.Delete(order.Id, new DeleteOrderHandler(repository, NullLogger<DeleteOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status409Conflict, ControllerTestSetup.StatusOf(actionResult));
    }

    [TestMethod]
    public async Task Delete_UnknownOrder_ReturnsStatus404()
    {
        repository.GetWithBoardsAsync(Arg.Any<Guid>(), CancellationToken).Returns((Order?)null);

        var actionResult = await controller.Delete(Guid.CreateVersion7(), new DeleteOrderHandler(repository, NullLogger<DeleteOrderHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult));
    }
}
