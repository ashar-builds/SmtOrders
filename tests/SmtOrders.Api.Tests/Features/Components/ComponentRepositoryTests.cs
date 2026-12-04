using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class ComponentRepositoryTests(TestContext testContext) : IDisposable
{
    private readonly SqliteTestDatabase database = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => database.Dispose();

    [TestMethod]
    public async Task Add_ThenSave_PersistsStandaloneComponent()
    {
        var component = TestData.NewComponent("Resistor 10k", 25);
        await using (var writeContext = database.CreateContext())
        {
            var repository = new ComponentRepository(writeContext);
            repository.Add(component);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var stored = await new ComponentRepository(readContext).FindAsync(component.Id, CancellationToken);

        Assert.IsNotNull(stored);
        Assert.AreEqual("Resistor 10k", stored.Description);
        Assert.AreEqual(25, stored.Quantity);
    }

    [TestMethod]
    public async Task GetAsync_ExistingComponent_ReturnsItWithoutTracking()
    {
        var component = TestData.NewComponent("Fuse", 3);
        await SeedAsync(component);

        await using var readContext = database.CreateContext();
        var stored = await new ComponentRepository(readContext).GetAsync(component.Id, CancellationToken);

        Assert.IsNotNull(stored);
        Assert.AreEqual("Fuse", stored.Description);
        Assert.IsEmpty(readContext.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task GetAsync_UnknownId_ReturnsNull()
    {
        await using var context = database.CreateContext();

        Assert.IsNull(await new ComponentRepository(context).GetAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetByIdsAsync_MixOfKnownAndUnknownIds_ReturnsOnlyTheKnownOnes()
    {
        var first = TestData.NewComponent("First");
        var second = TestData.NewComponent("Second");
        var third = TestData.NewComponent("Third");
        await SeedAsync(first, second, third);

        await using var readContext = database.CreateContext();
        var found = await new ComponentRepository(readContext).GetByIdsAsync([first.Id, third.Id, Guid.CreateVersion7()], CancellationToken);

        CollectionAssert.AreEquivalent(new[] { first.Id, third.Id }, found.Select(component => component.Id).ToArray());
    }

    [TestMethod]
    public async Task GetByIdsAsync_NoMatches_ReturnsEmptyList()
    {
        await using var context = database.CreateContext();

        var found = await new ComponentRepository(context).GetByIdsAsync([Guid.CreateVersion7()], CancellationToken);

        Assert.IsEmpty(found);
    }

    [TestMethod]
    public async Task GetWithBoardsAsync_ComponentUsedByTwoBoards_ReturnsBothBoards()
    {
        var component = TestData.NewComponent();
        await SeedAsync(TestData.NewBoard("Front", component), TestData.NewBoard("Rear", component));

        await using var readContext = database.CreateContext();
        var stored = await new ComponentRepository(readContext).GetWithBoardsAsync(component.Id, CancellationToken);

        Assert.IsNotNull(stored);
        CollectionAssert.AreEquivalent(new[] { "Front", "Rear" }, stored.Boards.Select(board => board.Description).ToArray());
    }

    [TestMethod]
    public async Task GetWithBoardsAsync_UnknownId_ReturnsNull()
    {
        await using var context = database.CreateContext();

        Assert.IsNull(await new ComponentRepository(context).GetWithBoardsAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetAllAsync_WithoutFilter_ReturnsEveryComponentIncludingUnusedOnes()
    {
        var used = TestData.NewComponent("Used");
        var unused = TestData.NewComponent("Unused");
        await SeedAsync(unused, TestData.NewBoard("Board", used));

        await using var readContext = database.CreateContext();
        var components = await new ComponentRepository(readContext).GetAllAsync(null, CancellationToken);

        CollectionAssert.AreEquivalent(new[] { "Used", "Unused" }, components.Select(component => component.Description).ToArray());
        Assert.IsEmpty(readContext.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task GetAllAsync_WithBoardFilter_ReturnsOnlyComponentsOnThatBoardAndSharedOnesForBothBoards()
    {
        var shared = TestData.NewComponent("Shared");
        var onlyFront = TestData.NewComponent("OnlyFront");
        var onlyRear = TestData.NewComponent("OnlyRear");
        var front = TestData.NewBoard("Front", shared, onlyFront);
        var rear = TestData.NewBoard("Rear", shared, onlyRear);
        await SeedAsync(front, rear);

        await using var readContext = database.CreateContext();
        var repository = new ComponentRepository(readContext);

        var frontComponents = await repository.GetAllAsync(front.Id, CancellationToken);
        var rearComponents = await repository.GetAllAsync(rear.Id, CancellationToken);

        CollectionAssert.AreEquivalent(new[] { "Shared", "OnlyFront" }, frontComponents.Select(component => component.Description).ToArray());
        CollectionAssert.AreEquivalent(new[] { "Shared", "OnlyRear" }, rearComponents.Select(component => component.Description).ToArray());
    }

    [TestMethod]
    public async Task GetAllAsync_FilterWithoutComponents_ReturnsEmptyList()
    {
        await using var context = database.CreateContext();

        var components = await new ComponentRepository(context).GetAllAsync(Guid.CreateVersion7(), CancellationToken);

        Assert.IsEmpty(components);
    }

    [TestMethod]
    public async Task Remove_UnusedComponent_DeletesComponent()
    {
        var component = TestData.NewComponent();
        await SeedAsync(component);
        await using var context = database.CreateContext();
        var repository = new ComponentRepository(context);
        var tracked = await repository.FindAsync(component.Id, CancellationToken);

        repository.Remove(tracked!);
        await repository.SaveChangesAsync(CancellationToken);

        Assert.IsNull(await new ComponentRepository(database.CreateContext()).GetAsync(component.Id, CancellationToken));
    }

    [TestMethod]
    public async Task Remove_ComponentUsedByABoard_IsRefusedByTheDatabase()
    {
        var component = TestData.NewComponent();
        await SeedAsync(TestData.NewBoard("Board", component));
        await using var context = database.CreateContext();
        var repository = new ComponentRepository(context);
        var tracked = await repository.FindAsync(component.Id, CancellationToken);
        repository.Remove(tracked!);

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => repository.SaveChangesAsync(CancellationToken));
    }

    private async Task SeedAsync(params object[] entities)
    {
        await using var context = database.CreateContext();
        context.AddRange(entities);
        await context.SaveChangesAsync(CancellationToken);
    }
}
