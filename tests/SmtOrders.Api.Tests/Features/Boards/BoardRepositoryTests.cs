using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class BoardRepositoryTests(TestContext testContext) : IDisposable
{
    private readonly SqliteTestDatabase database = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => database.Dispose();

    [TestMethod]
    public async Task Add_BoardWithComponents_PersistsBoardDimensionsAndLinks()
    {
        var resistor = TestData.NewComponent("Resistor");
        var diode = TestData.NewComponent("Diode");
        var board = TestData.NewBoard("Main board", resistor, diode);
        await using (var writeContext = database.CreateContext())
        {
            writeContext.AddRange(resistor, diode);
            var repository = new BoardRepository(writeContext);
            repository.Add(board);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var stored = await new BoardRepository(readContext).GetWithComponentsAsync(board.Id, CancellationToken);

        Assert.IsNotNull(stored);
        Assert.AreEqual("Main board", stored.Description);
        Assert.AreEqual(100.5m, stored.Length);
        Assert.AreEqual(50.25m, stored.Width);
        CollectionAssert.AreEquivalent(new[] { "Resistor", "Diode" }, stored.Components.Select(component => component.Description).ToArray());
    }

    [TestMethod]
    public async Task GetByIdsAsync_MixOfKnownAndUnknownIds_ReturnsOnlyTheKnownOnes()
    {
        var first = TestData.NewBoard("First");
        var second = TestData.NewBoard("Second");
        await SeedAsync(first, second);

        await using var readContext = database.CreateContext();
        var found = await new BoardRepository(readContext).GetByIdsAsync([second.Id, Guid.CreateVersion7()], CancellationToken);

        Assert.AreEqual(second.Id, Assert.ContainsSingle(found).Id);
    }

    [TestMethod]
    public async Task GetWithComponentsAsync_UnknownId_ReturnsNull()
    {
        await using var context = database.CreateContext();

        Assert.IsNull(await new BoardRepository(context).GetWithComponentsAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetWithOrdersAsync_BoardInTwoOrders_ReturnsBothOrders()
    {
        var board = TestData.NewBoard();
        await SeedAsync(TestData.NewOrder("January", board), TestData.NewOrder("February", board));

        await using var readContext = database.CreateContext();
        var stored = await new BoardRepository(readContext).GetWithOrdersAsync(board.Id, CancellationToken);

        Assert.IsNotNull(stored);
        CollectionAssert.AreEquivalent(new[] { "January", "February" }, stored.Orders.Select(order => order.Description).ToArray());
    }

    [TestMethod]
    public async Task GetWithOrdersAsync_UnknownId_ReturnsNull()
    {
        await using var context = database.CreateContext();

        Assert.IsNull(await new BoardRepository(context).GetWithOrdersAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetDetailsAsync_ExistingBoard_ReturnsComponentsWithoutTracking()
    {
        var board = TestData.NewBoard("Board", TestData.NewComponent("Inductor"));
        await SeedAsync(board);

        await using var readContext = database.CreateContext();
        var stored = await new BoardRepository(readContext).GetDetailsAsync(board.Id, CancellationToken);

        Assert.IsNotNull(stored);
        Assert.AreEqual("Inductor", Assert.ContainsSingle(stored.Components).Description);
        Assert.IsEmpty(readContext.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task GetDetailsAsync_UnknownId_ReturnsNull()
    {
        await using var context = database.CreateContext();

        Assert.IsNull(await new BoardRepository(context).GetDetailsAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetAllDetailsAsync_WithoutFilter_ReturnsEveryBoardIncludingUnusedOnes()
    {
        var used = TestData.NewBoard("Used");
        var unused = TestData.NewBoard("Unused");
        await SeedAsync(unused, TestData.NewOrder("Order", used));

        await using var readContext = database.CreateContext();
        var boards = await new BoardRepository(readContext).GetAllDetailsAsync(null, CancellationToken);

        CollectionAssert.AreEquivalent(new[] { "Used", "Unused" }, boards.Select(board => board.Description).ToArray());
        Assert.IsEmpty(readContext.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task GetAllDetailsAsync_WithOrderFilter_ReturnsOnlyThatOrdersBoardsWithComponents()
    {
        var shared = TestData.NewBoard("Shared", TestData.NewComponent("Resistor"));
        var onlyJanuary = TestData.NewBoard("OnlyJanuary");
        var onlyFebruary = TestData.NewBoard("OnlyFebruary");
        var january = TestData.NewOrder("January", shared, onlyJanuary);
        var february = TestData.NewOrder("February", shared, onlyFebruary);
        await SeedAsync(january, february);

        await using var readContext = database.CreateContext();
        var repository = new BoardRepository(readContext);

        var januaryBoards = await repository.GetAllDetailsAsync(january.Id, CancellationToken);
        var februaryBoards = await repository.GetAllDetailsAsync(february.Id, CancellationToken);

        CollectionAssert.AreEquivalent(new[] { "Shared", "OnlyJanuary" }, januaryBoards.Select(board => board.Description).ToArray());
        CollectionAssert.AreEquivalent(new[] { "Shared", "OnlyFebruary" }, februaryBoards.Select(board => board.Description).ToArray());
        Assert.ContainsSingle(januaryBoards.Single(board => board.Description == "Shared").Components);
    }

    [TestMethod]
    public async Task GetAllDetailsAsync_FilterWithoutBoards_ReturnsEmptyList()
    {
        await using var context = database.CreateContext();

        var boards = await new BoardRepository(context).GetAllDetailsAsync(Guid.CreateVersion7(), CancellationToken);

        Assert.IsEmpty(boards);
    }

    [TestMethod]
    public async Task ReplaceComponents_ThenSave_ReleasesTheRemovedAndLinksTheAddedWithoutDeletingAnyComponent()
    {
        var kept = TestData.NewComponent("Kept");
        var released = TestData.NewComponent("Released");
        var added = TestData.NewComponent("Added");
        var board = TestData.NewBoard("Board", kept, released);
        await SeedAsync(board, added);

        await using (var updateContext = database.CreateContext())
        {
            var repository = new BoardRepository(updateContext);
            var tracked = await repository.GetWithComponentsAsync(board.Id, CancellationToken);
            var selection = await updateContext.Components.Where(component => component.Id == kept.Id || component.Id == added.Id).ToListAsync(CancellationToken);
            tracked!.ReplaceComponents(selection);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var stored = await new BoardRepository(readContext).GetWithComponentsAsync(board.Id, CancellationToken);
        CollectionAssert.AreEquivalent(new[] { "Kept", "Added" }, stored!.Components.Select(component => component.Description).ToArray());
        Assert.AreEqual(3, await readContext.Components.CountAsync(CancellationToken));
    }

    [TestMethod]
    public async Task Remove_BoardWithComponentsAndNoOrder_DeletesBoardAndItsLinksButKeepsTheComponents()
    {
        var component = TestData.NewComponent();
        var board = TestData.NewBoard("Board", component);
        await SeedAsync(board);

        await using (var deleteContext = database.CreateContext())
        {
            var repository = new BoardRepository(deleteContext);
            var tracked = await repository.GetWithOrdersAsync(board.Id, CancellationToken);
            repository.Remove(tracked!);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        Assert.IsNull(await new BoardRepository(readContext).GetDetailsAsync(board.Id, CancellationToken));
        Assert.AreEqual(1, await readContext.Components.CountAsync(CancellationToken));
        Assert.AreEqual(0, await readContext.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM BoardComponents").SingleAsync(CancellationToken));
    }

    [TestMethod]
    public async Task Remove_BoardUsedByAnOrder_IsRefusedByTheDatabase()
    {
        var board = TestData.NewBoard();
        await SeedAsync(TestData.NewOrder("Order", board));
        await using var context = database.CreateContext();
        var repository = new BoardRepository(context);
        var tracked = await repository.FindAsync(board.Id, CancellationToken);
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
