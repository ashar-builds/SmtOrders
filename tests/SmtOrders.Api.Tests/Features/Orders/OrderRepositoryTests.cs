using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class OrderRepositoryTests(TestContext testContext) : IDisposable
{
    private readonly SqliteTestDatabase database = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => database.Dispose();

    [TestMethod]
    public async Task Add_OrderWithBoards_PersistsOrderDateAndLinks()
    {
        var front = TestData.NewBoard("Front");
        var rear = TestData.NewBoard("Rear");
        var order = TestData.NewOrder("Persisted", front, rear);
        await using (var writeContext = database.CreateContext())
        {
            writeContext.AddRange(front, rear);
            var repository = new OrderRepository(writeContext);
            repository.Add(order);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var stored = await new OrderRepository(readContext).GetWithBoardsAsync(order.Id, CancellationToken);

        Assert.IsNotNull(stored);
        Assert.AreEqual("Persisted", stored.Description);
        Assert.AreEqual(order.OrderDate, stored.OrderDate);
        CollectionAssert.AreEquivalent(new[] { "Front", "Rear" }, stored.Boards.Select(board => board.Description).ToArray());
    }

    [TestMethod]
    public async Task FindAsync_UnknownId_ReturnsNull()
    {
        await using var context = database.CreateContext();

        Assert.IsNull(await new OrderRepository(context).FindAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetByIdsAsync_MixOfKnownAndUnknownIds_ReturnsOnlyTheKnownOnes()
    {
        var first = TestData.NewOrder("First");
        var second = TestData.NewOrder("Second");
        await SeedAsync(first, second);

        await using var readContext = database.CreateContext();
        var found = await new OrderRepository(readContext).GetByIdsAsync([first.Id, Guid.CreateVersion7()], CancellationToken);

        Assert.AreEqual(first.Id, Assert.ContainsSingle(found).Id);
    }

    [TestMethod]
    public async Task GetWithBoardsAsync_UnknownId_ReturnsNull()
    {
        await using var context = database.CreateContext();

        Assert.IsNull(await new OrderRepository(context).GetWithBoardsAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetWithBoardsAndComponentsAsync_NestedData_ReturnsFullTreeWithoutTracking()
    {
        var order = TestData.NewOrder("Order", TestData.NewBoard("Board", TestData.NewComponent("Resistor", 4)));
        await SeedAsync(order);

        await using var readContext = database.CreateContext();
        var stored = await new OrderRepository(readContext).GetWithBoardsAndComponentsAsync(order.Id, CancellationToken);

        Assert.IsNotNull(stored);
        var storedBoard = Assert.ContainsSingle(stored.Boards);
        var storedComponent = Assert.ContainsSingle(storedBoard.Components);
        Assert.AreEqual("Resistor", storedComponent.Description);
        Assert.AreEqual(4, storedComponent.Quantity);
        Assert.IsEmpty(readContext.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task GetWithBoardsAndComponentsAsync_UnknownId_ReturnsNull()
    {
        await using var context = database.CreateContext();

        Assert.IsNull(await new OrderRepository(context).GetWithBoardsAndComponentsAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetAllWithBoardsAndComponentsAsync_BoardSharedByTwoOrders_AppearsInBothTrees()
    {
        var shared = TestData.NewBoard("Shared", TestData.NewComponent("Resistor"));
        var first = TestData.NewOrder("First", shared);
        var second = TestData.NewOrder("Second", shared, TestData.NewBoard("Own"));
        var empty = TestData.NewOrder("Empty");
        await SeedAsync(first, second, empty);

        await using var readContext = database.CreateContext();
        var orders = await new OrderRepository(readContext).GetAllWithBoardsAndComponentsAsync(CancellationToken);

        Assert.HasCount(3, orders);
        var firstStored = orders.Single(order => order.Id == first.Id);
        var secondStored = orders.Single(order => order.Id == second.Id);
        Assert.AreEqual("Shared", Assert.ContainsSingle(firstStored.Boards).Description);
        Assert.ContainsSingle(firstStored.Boards.Single().Components);
        CollectionAssert.AreEquivalent(new[] { "Shared", "Own" }, secondStored.Boards.Select(board => board.Description).ToArray());
        Assert.IsEmpty(orders.Single(order => order.Id == empty.Id).Boards);
        Assert.IsEmpty(readContext.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task GetAllWithBoardsAndComponentsAsync_NoOrders_ReturnsEmptyList()
    {
        await using var context = database.CreateContext();

        var orders = await new OrderRepository(context).GetAllWithBoardsAndComponentsAsync(CancellationToken);

        Assert.IsEmpty(orders);
    }

    [TestMethod]
    public async Task ReplaceBoards_ThenSave_ReleasesTheRemovedAndLinksTheAddedWithoutDeletingAnyBoard()
    {
        var kept = TestData.NewBoard("Kept");
        var released = TestData.NewBoard("Released");
        var added = TestData.NewBoard("Added");
        var order = TestData.NewOrder("Order", kept, released);
        await SeedAsync(order, added);

        await using (var updateContext = database.CreateContext())
        {
            var repository = new OrderRepository(updateContext);
            var tracked = await repository.GetWithBoardsAsync(order.Id, CancellationToken);
            var selection = await updateContext.Boards.Where(board => board.Id == kept.Id || board.Id == added.Id).ToListAsync(CancellationToken);
            tracked!.ReplaceBoards(selection);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var stored = await new OrderRepository(readContext).GetWithBoardsAsync(order.Id, CancellationToken);
        CollectionAssert.AreEquivalent(new[] { "Kept", "Added" }, stored!.Boards.Select(board => board.Description).ToArray());
        Assert.AreEqual(3, await readContext.Boards.CountAsync(CancellationToken));
    }

    [TestMethod]
    public async Task Remove_OrderWithBoards_DeletesOrderAndItsLinksButKeepsTheBoards()
    {
        var board = TestData.NewBoard();
        var order = TestData.NewOrder("Order", board);
        var otherOrder = TestData.NewOrder("Other", board);
        await SeedAsync(order, otherOrder);

        await using (var deleteContext = database.CreateContext())
        {
            var repository = new OrderRepository(deleteContext);
            var tracked = await repository.FindAsync(order.Id, CancellationToken);
            repository.Remove(tracked!);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        Assert.IsNull(await new OrderRepository(readContext).FindAsync(order.Id, CancellationToken));
        Assert.AreEqual(1, await readContext.Boards.CountAsync(CancellationToken));
        var remaining = await new OrderRepository(readContext).GetWithBoardsAsync(otherOrder.Id, CancellationToken);
        Assert.AreEqual(board.Id, Assert.ContainsSingle(remaining!.Boards).Id);
    }

    private async Task SeedAsync(params object[] entities)
    {
        await using var context = database.CreateContext();
        context.AddRange(entities);
        await context.SaveChangesAsync(CancellationToken);
    }
}
