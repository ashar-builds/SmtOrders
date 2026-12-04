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
    public async Task Add_ThenSave_PersistsOrder()
    {
        var order = TestData.NewOrder("Persisted");
        await using (var writeContext = database.CreateContext())
        {
            var repository = new OrderRepository(writeContext);
            repository.Add(order);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var stored = await new OrderRepository(readContext).FindAsync(order.Id, CancellationToken);

        Assert.IsNotNull(stored);
        Assert.AreEqual("Persisted", stored.Description);
        Assert.AreEqual(order.OrderDate, stored.OrderDate);
    }

    [TestMethod]
    public async Task FindAsync_UnknownId_ReturnsNull()
    {
        await using var context = database.CreateContext();

        var found = await new OrderRepository(context).FindAsync(Guid.CreateVersion7(), CancellationToken);

        Assert.IsNull(found);
    }

    [TestMethod]
    public async Task ExistsAsync_ExistingOrder_ReturnsTrue()
    {
        var order = TestData.NewOrder();
        await using var context = database.CreateContext();
        var repository = new OrderRepository(context);
        repository.Add(order);
        await repository.SaveChangesAsync(CancellationToken);

        Assert.IsTrue(await repository.ExistsAsync(order.Id, CancellationToken));
    }

    [TestMethod]
    public async Task ExistsAsync_UnknownId_ReturnsFalse()
    {
        await using var context = database.CreateContext();

        Assert.IsFalse(await new OrderRepository(context).ExistsAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetWithBoardsAsync_OrderWithBoards_ReturnsBoards()
    {
        var order = TestData.NewOrder();
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.Add(order);
            writeContext.Boards.Add(TestData.NewBoard(order.Id, "First"));
            writeContext.Boards.Add(TestData.NewBoard(order.Id, "Second"));
            await writeContext.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var stored = await new OrderRepository(readContext).GetWithBoardsAsync(order.Id, CancellationToken);

        Assert.IsNotNull(stored);
        Assert.HasCount(2, stored.Boards);
    }

    [TestMethod]
    public async Task GetWithBoardsAsync_UnknownId_ReturnsNull()
    {
        await using var context = database.CreateContext();

        var stored = await new OrderRepository(context).GetWithBoardsAsync(Guid.CreateVersion7(), CancellationToken);

        Assert.IsNull(stored);
    }

    [TestMethod]
    public async Task GetWithBoardsAndComponentsAsync_NestedData_ReturnsFullTreeWithoutTracking()
    {
        var order = TestData.NewOrder();
        var board = TestData.NewBoard(order.Id);
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.Add(order);
            writeContext.Boards.Add(board);
            writeContext.Components.Add(TestData.NewComponent(board.Id, "Resistor", 4));
            await writeContext.SaveChangesAsync(CancellationToken);
        }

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
    public async Task GetAllWithBoardsAndComponentsAsync_MultipleOrders_ReturnsEveryOrderWithItsOwnTree()
    {
        var first = TestData.NewOrder("First");
        var second = TestData.NewOrder("Second");
        var board = TestData.NewBoard(first.Id);
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.AddRange(first, second);
            writeContext.Boards.Add(board);
            writeContext.Components.Add(TestData.NewComponent(board.Id));
            await writeContext.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var orders = await new OrderRepository(readContext).GetAllWithBoardsAndComponentsAsync(CancellationToken);

        Assert.HasCount(2, orders);
        var firstStored = orders.Single(order => order.Id == first.Id);
        Assert.ContainsSingle(Assert.ContainsSingle(firstStored.Boards).Components);
        Assert.IsEmpty(orders.Single(order => order.Id == second.Id).Boards);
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
    public async Task Remove_OrderWithoutBoards_DeletesOrder()
    {
        var order = TestData.NewOrder();
        await using var context = database.CreateContext();
        var repository = new OrderRepository(context);
        repository.Add(order);
        await repository.SaveChangesAsync(CancellationToken);

        repository.Remove(order);
        await repository.SaveChangesAsync(CancellationToken);

        Assert.IsFalse(await repository.ExistsAsync(order.Id, CancellationToken));
    }

    [TestMethod]
    public async Task Remove_OrderWithBoards_ThrowsBecauseOfRestrictedForeignKey()
    {
        var order = TestData.NewOrder();
        await using (var seedContext = database.CreateContext())
        {
            seedContext.Orders.Add(order);
            seedContext.Boards.Add(TestData.NewBoard(order.Id));
            await seedContext.SaveChangesAsync(CancellationToken);
        }

        await using var deleteContext = database.CreateContext();
        var repository = new OrderRepository(deleteContext);
        var tracked = await repository.FindAsync(order.Id, CancellationToken);
        repository.Remove(tracked!);

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => repository.SaveChangesAsync(CancellationToken));
    }
}
