using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class GetComponentByIdHandlerTests(TestContext testContext)
{
    private readonly IComponentRepository repository = Substitute.For<IComponentRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingComponent_ReturnsComponent()
    {
        var component = TestData.NewComponent("Capacitor", 8);
        repository.GetAsync(component.Id, CancellationToken).Returns(component);

        var result = await new GetComponentByIdHandler(repository, NullLogger<GetComponentByIdHandler>.Instance).HandleAsync(component.Id, CancellationToken);

        var response = ResultAssert.Succeeded(result);
        Assert.AreEqual(component.Id, response.Id);
        Assert.AreEqual("Capacitor", response.Description);
        Assert.AreEqual(8, response.Quantity);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownComponent_ReturnsNotFound()
    {
        var id = Guid.CreateVersion7();
        repository.GetAsync(id, CancellationToken).Returns((Component?)null);

        var result = await new GetComponentByIdHandler(repository, NullLogger<GetComponentByIdHandler>.Instance).HandleAsync(id, CancellationToken);

        var error = ResultAssert.Failed<ComponentResponse, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
    }
}
