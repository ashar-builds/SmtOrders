using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class ComponentsControllerTests(TestContext testContext)
{
    private readonly IComponentRepository components = Substitute.For<IComponentRepository>();

    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly ComponentsController controller = ControllerTestSetup.Prepare(new ComponentsController());

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task GetAll_WithBoardFilter_ReturnsStatus200WithComponents()
    {
        var boardId = Guid.CreateVersion7();
        components.GetAllAsync(boardId, CancellationToken).Returns(new List<Component> { TestData.NewComponent(boardId) });

        var actionResult = await controller.GetAll(boardId, new GetComponentsHandler(components), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.ContainsSingle(ControllerTestSetup.ValueOf<IReadOnlyList<ComponentResponse>>(actionResult.Result));
    }

    [TestMethod]
    public async Task GetById_ExistingComponent_ReturnsStatus200WithComponent()
    {
        var component = TestData.NewComponent(Guid.CreateVersion7(), "Resistor");
        components.GetAsync(component.Id, CancellationToken).Returns(component);

        var actionResult = await controller.GetById(component.Id, new GetComponentByIdHandler(components), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual("Resistor", ControllerTestSetup.ValueOf<ComponentResponse>(actionResult.Result).Description);
    }

    [TestMethod]
    public async Task GetById_UnknownComponent_ReturnsStatus404()
    {
        components.GetAsync(Arg.Any<Guid>(), CancellationToken).Returns((Component?)null);

        var actionResult = await controller.GetById(Guid.CreateVersion7(), new GetComponentByIdHandler(components), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
    }

    [TestMethod]
    public async Task Create_ExistingBoard_ReturnsStatus201WithIdAndLocation()
    {
        var boardId = Guid.CreateVersion7();
        boards.ExistsAsync(boardId, CancellationToken).Returns(true);
        var request = new CreateComponentRequest { BoardId = boardId, Description = "Resistor", Quantity = 5 };

        var actionResult = await controller.Create(request, new CreateComponentHandler(components, boards, NullLogger<CreateComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status201Created, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreNotEqual(Guid.Empty, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
        Assert.AreEqual(ControllerTestSetup.LocationUrl, controller.Response.Headers.Location.ToString());
    }

    [TestMethod]
    public async Task Create_UnknownBoard_ReturnsStatus404()
    {
        boards.ExistsAsync(Arg.Any<Guid>(), CancellationToken).Returns(false);
        var request = new CreateComponentRequest { BoardId = Guid.CreateVersion7(), Description = "Resistor", Quantity = 5 };

        var actionResult = await controller.Create(request, new CreateComponentHandler(components, boards, NullLogger<CreateComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.IsFalse(controller.Response.Headers.ContainsKey("Location"));
    }

    [TestMethod]
    public async Task Update_ExistingComponent_ReturnsStatus200WithId()
    {
        var component = TestData.NewComponent(Guid.CreateVersion7());
        components.FindAsync(component.Id, CancellationToken).Returns(component);
        var request = new UpdateComponentRequest { Description = "New", Quantity = 9 };

        var actionResult = await controller.Update(component.Id, request, new UpdateComponentHandler(components, NullLogger<UpdateComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual(component.Id, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
    }

    [TestMethod]
    public async Task Update_UnknownComponent_ReturnsStatus404()
    {
        components.FindAsync(Arg.Any<Guid>(), CancellationToken).Returns((Component?)null);
        var request = new UpdateComponentRequest { Description = "New", Quantity = 9 };

        var actionResult = await controller.Update(Guid.CreateVersion7(), request, new UpdateComponentHandler(components, NullLogger<UpdateComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
    }

    [TestMethod]
    public async Task Delete_ExistingComponent_ReturnsStatus204()
    {
        var component = TestData.NewComponent(Guid.CreateVersion7());
        components.FindAsync(component.Id, CancellationToken).Returns(component);

        var actionResult = await controller.Delete(component.Id, new DeleteComponentHandler(components, NullLogger<DeleteComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status204NoContent, ControllerTestSetup.StatusOf(actionResult));
    }

    [TestMethod]
    public async Task Delete_UnknownComponent_ReturnsStatus404()
    {
        components.FindAsync(Arg.Any<Guid>(), CancellationToken).Returns((Component?)null);

        var actionResult = await controller.Delete(Guid.CreateVersion7(), new DeleteComponentHandler(components, NullLogger<DeleteComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult));
    }
}
