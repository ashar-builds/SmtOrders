using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class ComponentsControllerTests(TestContext testContext)
{
    private readonly IComponentRepository components = Substitute.For<IComponentRepository>();

    private readonly ComponentsController controller = ControllerTestSetup.Prepare(new ComponentsController());

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task GetAll_WithBoardFilter_ReturnsStatus200WithComponents()
    {
        var boardId = Guid.CreateVersion7();
        components.GetAllAsync(boardId, CancellationToken).Returns(new List<Component> { TestData.NewComponent() });

        var actionResult = await controller.GetAll(boardId, new GetComponentsHandler(components, NullLogger<GetComponentsHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.ContainsSingle(ControllerTestSetup.ValueOf<IReadOnlyList<ComponentResponse>>(actionResult.Result));
    }

    [TestMethod]
    public async Task GetById_ExistingComponent_ReturnsStatus200WithComponent()
    {
        var component = TestData.NewComponent("Resistor");
        components.GetAsync(component.Id, CancellationToken).Returns(component);

        var actionResult = await controller.GetById(component.Id, new GetComponentByIdHandler(components, NullLogger<GetComponentByIdHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreEqual("Resistor", ControllerTestSetup.ValueOf<ComponentResponse>(actionResult.Result).Description);
    }

    [TestMethod]
    public async Task GetById_UnknownComponent_ReturnsStatus404()
    {
        components.GetAsync(Arg.Any<Guid>(), CancellationToken).Returns((Component?)null);

        var actionResult = await controller.GetById(Guid.CreateVersion7(), new GetComponentByIdHandler(components, NullLogger<GetComponentByIdHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult.Result));
    }

    [TestMethod]
    public async Task Create_ValidRequest_ReturnsStatus201WithIdAndLocation()
    {
        var request = new CreateComponentRequest { Description = "Resistor", Quantity = 5 };

        var actionResult = await controller.Create(request, new CreateComponentHandler(components, NullLogger<CreateComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status201Created, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreNotEqual(Guid.Empty, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
        Assert.AreEqual(ControllerTestSetup.LocationUrl, controller.Response.Headers.Location.ToString());
    }

    [TestMethod]
    public async Task Update_ExistingComponent_ReturnsStatus200WithId()
    {
        var component = TestData.NewComponent();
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
    public async Task Delete_ComponentNoBoardUses_ReturnsStatus204()
    {
        var component = TestData.NewComponent();
        components.GetWithBoardsAsync(component.Id, CancellationToken).Returns(component);

        var actionResult = await controller.Delete(component.Id, new DeleteComponentHandler(components, NullLogger<DeleteComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status204NoContent, ControllerTestSetup.StatusOf(actionResult));
    }

    [TestMethod]
    public async Task Delete_ComponentUsedByABoard_ReturnsStatus409()
    {
        var component = TestData.NewComponent();
        TestData.NewBoard("Board", component);
        components.GetWithBoardsAsync(component.Id, CancellationToken).Returns(component);

        var actionResult = await controller.Delete(component.Id, new DeleteComponentHandler(components, NullLogger<DeleteComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status409Conflict, ControllerTestSetup.StatusOf(actionResult));
    }

    [TestMethod]
    public async Task Delete_UnknownComponent_ReturnsStatus404()
    {
        components.GetWithBoardsAsync(Arg.Any<Guid>(), CancellationToken).Returns((Component?)null);

        var actionResult = await controller.Delete(Guid.CreateVersion7(), new DeleteComponentHandler(components, NullLogger<DeleteComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(actionResult));
    }
}
