using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class UpdateComponentHandlerTests(TestContext testContext)
{
    private readonly IComponentRepository repository = Substitute.For<IComponentRepository>();

    private readonly FakeLogger<UpdateComponentHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingComponent_UpdatesOwnFieldsKeepsBoardsAndSaves()
    {
        var component = TestData.NewComponent("Old", 1);
        var board = TestData.NewBoard("Board", component);
        repository.FindAsync(component.Id, CancellationToken).Returns(component);
        var request = new UpdateComponentRequest { Description = "New", Quantity = 40 };

        var result = await new UpdateComponentHandler(repository, logger).HandleAsync(component.Id, request, CancellationToken);

        Assert.AreEqual(component.Id, ResultAssert.Succeeded(result).Id);
        Assert.AreEqual("New", component.Description);
        Assert.AreEqual(40, component.Quantity);
        Assert.AreSame(board, Assert.ContainsSingle(component.Boards));
        await repository.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ExistingComponent_LogsUpdate()
    {
        var component = TestData.NewComponent();
        repository.FindAsync(component.Id, CancellationToken).Returns(component);
        var request = new UpdateComponentRequest { Description = "New", Quantity = 2 };

        await new UpdateComponentHandler(repository, logger).HandleAsync(component.Id, request, CancellationToken);

        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(component.Id.ToString(), record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_UnknownComponent_ReturnsNotFoundAndDoesNotSave()
    {
        var id = Guid.CreateVersion7();
        repository.FindAsync(id, CancellationToken).Returns((Component?)null);
        var request = new UpdateComponentRequest { Description = "New", Quantity = 2 };

        var result = await new UpdateComponentHandler(repository, logger).HandleAsync(id, request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, NotFoundError>(result);
        Assert.Contains(id.ToString(), error.Title);
        await repository.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
