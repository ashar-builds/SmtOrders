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
    public async Task Add_ThenSave_PersistsComponent()
    {
        var order = TestData.NewOrder();
        var board = TestData.NewBoard(order.Id);
        var component = TestData.NewComponent(board.Id, "Resistor 10k", 25);
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.Add(order);
            writeContext.Boards.Add(board);
            var repository = new ComponentRepository(writeContext);
            repository.Add(component);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var stored = await new ComponentRepository(readContext).FindAsync(component.Id, CancellationToken);

        Assert.IsNotNull(stored);
        Assert.AreEqual("Resistor 10k", stored.Description);
        Assert.AreEqual(25, stored.Quantity);
        Assert.AreEqual(board.Id, stored.BoardId);
    }

    [TestMethod]
    public async Task Add_WithUnknownBoard_ThrowsBecauseOfForeignKey()
    {
        await using var context = database.CreateContext();
        var repository = new ComponentRepository(context);
        repository.Add(TestData.NewComponent(Guid.CreateVersion7()));

        await Assert.ThrowsExactlyAsync<DbUpdateException>(() => repository.SaveChangesAsync(CancellationToken));
    }

    [TestMethod]
    public async Task ExistsAsync_UnknownId_ReturnsFalse()
    {
        await using var context = database.CreateContext();

        Assert.IsFalse(await new ComponentRepository(context).ExistsAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task GetAsync_ExistingComponent_ReturnsItWithoutTracking()
    {
        var order = TestData.NewOrder();
        var board = TestData.NewBoard(order.Id);
        var component = TestData.NewComponent(board.Id, "Fuse", 3);
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.Add(order);
            writeContext.Boards.Add(board);
            writeContext.Components.Add(component);
            await writeContext.SaveChangesAsync(CancellationToken);
        }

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
    public async Task GetAllAsync_WithoutFilter_ReturnsComponentsOfEveryBoard()
    {
        var order = TestData.NewOrder();
        var firstBoard = TestData.NewBoard(order.Id, "First");
        var secondBoard = TestData.NewBoard(order.Id, "Second");
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.Add(order);
            writeContext.Boards.AddRange(firstBoard, secondBoard);
            writeContext.Components.Add(TestData.NewComponent(firstBoard.Id));
            writeContext.Components.Add(TestData.NewComponent(secondBoard.Id));
            await writeContext.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var components = await new ComponentRepository(readContext).GetAllAsync(null, CancellationToken);

        Assert.HasCount(2, components);
        Assert.IsEmpty(readContext.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task GetAllAsync_WithBoardFilter_ReturnsOnlyThatBoardsComponents()
    {
        var order = TestData.NewOrder();
        var firstBoard = TestData.NewBoard(order.Id, "First");
        var secondBoard = TestData.NewBoard(order.Id, "Second");
        await using (var writeContext = database.CreateContext())
        {
            writeContext.Orders.Add(order);
            writeContext.Boards.AddRange(firstBoard, secondBoard);
            writeContext.Components.Add(TestData.NewComponent(firstBoard.Id, "Wanted"));
            writeContext.Components.Add(TestData.NewComponent(secondBoard.Id, "Other"));
            await writeContext.SaveChangesAsync(CancellationToken);
        }

        await using var readContext = database.CreateContext();
        var components = await new ComponentRepository(readContext).GetAllAsync(firstBoard.Id, CancellationToken);

        Assert.AreEqual("Wanted", Assert.ContainsSingle(components).Description);
    }

    [TestMethod]
    public async Task GetAllAsync_FilterWithoutComponents_ReturnsEmptyList()
    {
        await using var context = database.CreateContext();

        var components = await new ComponentRepository(context).GetAllAsync(Guid.CreateVersion7(), CancellationToken);

        Assert.IsEmpty(components);
    }

    [TestMethod]
    public async Task Remove_Component_DeletesComponent()
    {
        var order = TestData.NewOrder();
        var board = TestData.NewBoard(order.Id);
        var component = TestData.NewComponent(board.Id);
        await using var context = database.CreateContext();
        context.Orders.Add(order);
        context.Boards.Add(board);
        context.Components.Add(component);
        await context.SaveChangesAsync(CancellationToken);
        var repository = new ComponentRepository(context);

        repository.Remove(component);
        await repository.SaveChangesAsync(CancellationToken);

        Assert.IsFalse(await repository.ExistsAsync(component.Id, CancellationToken));
    }
}
