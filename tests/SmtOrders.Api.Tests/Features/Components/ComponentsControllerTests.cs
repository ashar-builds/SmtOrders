using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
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
    public async Task GetAll_ReturnsStatus200WithThePage()
    {
        var page = new PagedResponse<ComponentResponse>([new ComponentResponse(Guid.CreateVersion7(), "one", 1)], 1, 1, 20);
        components.GetPageAsync(Arg.Any<ComponentQuery>(), CancellationToken).Returns(page);

        var actionResult = await controller.GetAll(new ComponentQuery(), new GetComponentsHandler(components, NullLogger<GetComponentsHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreSame(page, ControllerTestSetup.ValueOf<PagedResponse<ComponentResponse>>(actionResult.Result));
    }

    [TestMethod]
    public async Task GetById_ReturnsStatus200Or404()
    {
        var item = new ComponentResponse(Guid.CreateVersion7(), "one", 1);
        components.GetSummaryAsync(item.Id, CancellationToken).Returns(item);

        var found = await controller.GetById(item.Id, new GetComponentByIdHandler(components, NullLogger<GetComponentByIdHandler>.Instance), CancellationToken);
        var unknown = await controller.GetById(Guid.CreateVersion7(), new GetComponentByIdHandler(components, NullLogger<GetComponentByIdHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(found.Result));
        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(unknown.Result));
    }

    [TestMethod]
    public async Task Create_ReturnsStatus201WithIdAndLocation()
    {
        var request = new CreateComponentRequest { Description = "New", Quantity = 2 };

        var actionResult = await controller.Create(request, new CreateComponentHandler(components, NullLogger<CreateComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status201Created, ControllerTestSetup.StatusOf(actionResult.Result));
        Assert.AreNotEqual(Guid.Empty, ControllerTestSetup.ValueOf<IdResponse>(actionResult.Result).Id);
        Assert.AreEqual(ControllerTestSetup.LocationUrl, controller.Response.Headers.Location.ToString());
    }

    [TestMethod]
    public async Task Update_ReturnsStatus200Or404()
    {
        var component = TestData.NewComponent();
        components.FindAsync(component.Id, CancellationToken).Returns(component);
        var request = new UpdateComponentRequest { Description = "New", Quantity = 2 };

        var updated = await controller.Update(component.Id, request, new UpdateComponentHandler(components, NullLogger<UpdateComponentHandler>.Instance), CancellationToken);
        var unknown = await controller.Update(Guid.CreateVersion7(), request, new UpdateComponentHandler(components, NullLogger<UpdateComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status200OK, ControllerTestSetup.StatusOf(updated.Result));
        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(unknown.Result));
    }

    [TestMethod]
    public async Task Delete_ReturnsStatus204Or404()
    {
        var component = TestData.NewComponent();
        components.FindAsync(component.Id, CancellationToken).Returns(component);

        var deleted = await controller.Delete(component.Id, new DeleteComponentHandler(components, NullLogger<DeleteComponentHandler>.Instance), CancellationToken);
        var unknown = await controller.Delete(Guid.CreateVersion7(), new DeleteComponentHandler(components, NullLogger<DeleteComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status204NoContent, ControllerTestSetup.StatusOf(deleted));
        Assert.AreEqual(StatusCodes.Status404NotFound, ControllerTestSetup.StatusOf(unknown));
    }

    [TestMethod]
    public async Task Delete_ComponentInUse_ReturnsStatus409()
    {
        var component = TestData.NewComponent();
        components.FindAsync(component.Id, CancellationToken).Returns(component);
        components.IsUsedByABoardAsync(component.Id, CancellationToken).Returns(true);

        var actionResult = await controller.Delete(component.Id, new DeleteComponentHandler(components, NullLogger<DeleteComponentHandler>.Instance), CancellationToken);

        Assert.AreEqual(StatusCodes.Status409Conflict, ControllerTestSetup.StatusOf(actionResult));
    }
}
