using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class CreateBoardHandlerTests(TestContext testContext)
{
    private readonly IBoardRepository boards = Substitute.For<IBoardRepository>();

    private readonly IComponentRepository components = Substitute.For<IComponentRepository>();

    private readonly FakeLogger<CreateBoardHandler> logger = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_ExistingComponents_AddsBoardWithThemSavesAndReturnsItsId()
    {
        var resistor = TestData.NewComponent("Resistor");
        var diode = TestData.NewComponent("Diode");
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component> { resistor, diode });
        Board? added = null;
        boards.When(repo => repo.Add(Arg.Any<Board>())).Do(call => added = call.Arg<Board>());
        var request = new CreateBoardRequest
        {
            Description = "Main board",
            Length = 120.5m,
            Width = 80m,
            ComponentIds = [resistor.Id, diode.Id],
        };

        var result = await new CreateBoardHandler(boards, components, logger).HandleAsync(request, CancellationToken);

        var response = ResultAssert.Succeeded(result);
        Assert.IsNotNull(added);
        Assert.AreEqual(added.Id, response.Id);
        Assert.AreEqual("Main board", added.Description);
        Assert.AreEqual(120.5m, added.Length);
        Assert.AreEqual(80m, added.Width);
        CollectionAssert.AreEquivalent(new[] { resistor, diode }, added.Components.ToArray());
        Assert.AreEqual(7, response.Id.Version);
        await boards.Received(1).SaveChangesAsync(CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ExistingComponents_AsksTheRepositoryForExactlyTheRequestedIds()
    {
        var component = TestData.NewComponent();
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component> { component });
        var request = new CreateBoardRequest { Description = "Board", Length = 1m, Width = 1m, ComponentIds = [component.Id] };

        await new CreateBoardHandler(boards, components, logger).HandleAsync(request, CancellationToken);

        await components.Received(1).GetByIdsAsync(
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.Count == 1 && ids.Contains(component.Id)),
            CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_ExistingComponents_LogsCreationWithCount()
    {
        var component = TestData.NewComponent();
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component> { component });
        var request = new CreateBoardRequest { Description = "Board", Length = 1m, Width = 1m, ComponentIds = [component.Id] };

        var result = await new CreateBoardHandler(boards, components, logger).HandleAsync(request, CancellationToken);

        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information));
        Assert.AreEqual(LogLevel.Information, record.Level);
        Assert.Contains(ResultAssert.Succeeded(result).Id.ToString(), record.Message);
        Assert.Contains("1 components", record.Message);
    }

    [TestMethod]
    public async Task HandleAsync_SomeComponentsUnknown_ReturnsNotFoundNamingOnlyTheMissingOnesAndSavesNothing()
    {
        var known = TestData.NewComponent();
        var unknown = Guid.CreateVersion7();
        components.GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), CancellationToken).Returns(new List<Component> { known });
        var request = new CreateBoardRequest { Description = "Board", Length = 1m, Width = 1m, ComponentIds = [known.Id, unknown] };

        var result = await new CreateBoardHandler(boards, components, logger).HandleAsync(request, CancellationToken);

        var error = ResultAssert.Failed<IdResponse, NotFoundError>(result);
        Assert.Contains(unknown.ToString(), error.Title);
        Assert.DoesNotContain(known.Id.ToString(), error.Title);
        Assert.Contains("Components", error.Title);
        boards.DidNotReceive().Add(Arg.Any<Board>());
        await boards.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        Assert.AreEqual(LogLevel.Warning, Assert.ContainsSingle(logger.Collector.GetSnapshot().Where(entry => entry.Level >= LogLevel.Information)).Level);
    }
}
