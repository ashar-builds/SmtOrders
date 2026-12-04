using Microsoft.EntityFrameworkCore;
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
    public async Task Add_ThenSave_PersistsBoardWithDimensions()
    {
        var order = TestData.NewOrder();
        var board = TestData.NewBoard(order.Id, "Main board");
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.Add(order);
            var repository = new BoardRepository(writeContext);
            repository.Add(board);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var stored = await new BoardRepository(readContext).FindAsync(board.Id, CancellationToken);

        Assert.IsNotNull(stored);
        Assert.AreEqual("Main board", stored.Description);
        Assert.AreEqual(100.5m, stored.Length);
        Assert.AreEqual(50.25m, stored.Width);
        Assert.AreEqual(order.Id, stored.OrderId);
    }

    [TestMethod]
    public async Task Add_WithUnknownOrder_ThrowsBecauseOfForeignKey()
    {
        await using var context = database.CreateContext();
        var repository = new BoardRepository(context);
        repository.Add(TestData.NewBoard(Guid.CreateVersion7()));

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => repository.SaveChangesAsync(CancellationToken));
    }

    [TestMethod]
    public async Task GetWithComponentsAsync_BoardWithComponents_ReturnsComponents()
    {
        var order = TestData.NewOrder();
        var board = TestData.NewBoard(order.Id);
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.Add(order);
            writeContext.Boards.Add(board);
            writeContext.Components.Add(TestData.NewComponent(board.Id, "Capacitor"));
            writeContext.Components.Add(TestData.NewComponent(board.Id, "Diode"));
            await writeContext.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var stored = await new BoardRepository(readContext).GetWithComponentsAsync(board.Id, CancellationToken);

        Assert.IsNotNull(stored);
        Assert.HasCount(2, stored.Components);
    }

    [TestMethod]
    public async Task GetWithComponentsAsync_UnknownId_ReturnsNull()
    {
        await using var context = database.CreateContext();

        var stored = await new BoardRepository(context).GetWithComponentsAsync(Guid.CreateVersion7(), CancellationToken);

        Assert.IsNull(stored);
    }

    [TestMethod]
    public async Task Remove_BoardWithComponents_ThrowsBecauseOfRestrictedForeignKey()
    {
        var order = TestData.NewOrder();
        var board = TestData.NewBoard(order.Id);
        await using (var seedContext = database.CreateContext())
        {
            seedContext.Orders.Add(order);
            seedContext.Boards.Add(board);
            seedContext.Components.Add(TestData.NewComponent(board.Id));
            await seedContext.SaveChangesAsync(CancellationToken);
        }

        await using var deleteContext = database.CreateContext();
        var repository = new BoardRepository(deleteContext);
        var tracked = await repository.FindAsync(board.Id, CancellationToken);
        repository.Remove(tracked!);

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => repository.SaveChangesAsync(CancellationToken));
    }

    [TestMethod]
    public async Task GetDetailsAsync_ExistingBoard_ReturnsComponentsWithoutTracking()
    {
        var order = TestData.NewOrder();
        var board = TestData.NewBoard(order.Id);
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.Add(order);
            writeContext.Boards.Add(board);
            writeContext.Components.Add(TestData.NewComponent(board.Id, "Inductor"));
            await writeContext.SaveChangesAsync(CancellationToken);
        }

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

        var stored = await new BoardRepository(context).GetDetailsAsync(Guid.CreateVersion7(), CancellationToken);

        Assert.IsNull(stored);
    }

    [TestMethod]
    public async Task GetAllDetailsAsync_WithoutFilter_ReturnsBoardsOfEveryOrder()
    {
        var firstOrder = TestData.NewOrder("First");
        var secondOrder = TestData.NewOrder("Second");
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.AddRange(firstOrder, secondOrder);
            writeContext.Boards.Add(TestData.NewBoard(firstOrder.Id));
            writeContext.Boards.Add(TestData.NewBoard(secondOrder.Id));
            await writeContext.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var boards = await new BoardRepository(readContext).GetAllDetailsAsync(null, CancellationToken);

        Assert.HasCount(2, boards);
        Assert.IsEmpty(readContext.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task GetAllDetailsAsync_WithOrderFilter_ReturnsOnlyThatOrdersBoardsWithComponents()
    {
        var firstOrder = TestData.NewOrder("First");
        var secondOrder = TestData.NewOrder("Second");
        var wanted = TestData.NewBoard(firstOrder.Id, "Wanted");
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.AddRange(firstOrder, secondOrder);
            writeContext.Boards.Add(wanted);
            writeContext.Boards.Add(TestData.NewBoard(secondOrder.Id, "Other"));
            writeContext.Components.Add(TestData.NewComponent(wanted.Id));
            await writeContext.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var boards = await new BoardRepository(readContext).GetAllDetailsAsync(firstOrder.Id, CancellationToken);

        var stored = Assert.ContainsSingle(boards);
        Assert.AreEqual("Wanted", stored.Description);
        Assert.ContainsSingle(stored.Components);
    }

    [TestMethod]
    public async Task GetAllDetailsAsync_FilterWithoutBoards_ReturnsEmptyList()
    {
        await using var context = database.CreateContext();

        var boards = await new BoardRepository(context).GetAllDetailsAsync(Guid.CreateVersion7(), CancellationToken);

        Assert.IsEmpty(boards);
    }

    [TestMethod]
    public async Task Remove_BoardWithoutComponents_DeletesBoard()
    {
        var order = TestData.NewOrder();
        var board = TestData.NewBoard(order.Id);
        await using var context = database.CreateContext();
        context.Orders.Add(order);
        context.Boards.Add(board);
        await context.SaveChangesAsync(CancellationToken);
        var repository = new BoardRepository(context);

        repository.Remove(board);
        await repository.SaveChangesAsync(CancellationToken);

        Assert.IsFalse(await repository.ExistsAsync(board.Id, CancellationToken));
    }
}
