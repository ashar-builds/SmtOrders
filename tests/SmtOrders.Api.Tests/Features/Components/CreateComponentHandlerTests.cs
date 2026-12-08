using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Components;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class CreateComponentHandlerTests(TestContext testContext)
{
    private readonly IComponentRepository repository = Substitute.For<IComponentRepository>();

    private readonly FakeLogger<CreateComponentHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ValidRequest_AddsStandaloneComponentSavesAndReturnsItsId()
    {
        Component? added = null;
        repository.When(repo => repo.Add(Arg.Any<Component>())).Do(call => added = call.Arg<Component>());
        var request = new CreateComponentRequest { Description = "Resistor 10k", Quantity = 25 };

        var result = await new CreateComponentHandler(repository, logger).HandleAsync(request, CancellationToken);

        var response = ResultAssert.Succeeded(result);
        Assert.IsNotNull(added);
        Assert.AreEqual(added.Id, response.Id);
        Assert.AreEqual("Resistor 10k", added.Description);
        Assert.AreEqual(25, added.Quantity);
        Assert.IsEmpty(added.Boards);
        Assert.AreEqual(7, response.Id.Version);
        await repository.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ValidRequest_LogsCreationWithComponentId()
    {
        var request = new CreateComponentRequest { Description = "Resistor", Quantity = 1 };

        var result = await new CreateComponentHandler(repository, logger).HandleAsync(request, CancellationToken);

        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(ResultAssert.Succeeded(result).Id.ToString(), record.Message);
    }
}
