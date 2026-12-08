using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Orders;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Api.Tests.Features.Orders;

[TestClass]
public sealed class OrderRepositoryTests(TestContext testContext) : IDisposable
{
    private readonly SqliteTestDatabase database = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => database.Dispose();

    private async Task SeedAsync(params Order[] orders)
    {
        await using var context = database.CreateContext();
        context.Orders.AddRange(orders);
        await context.SaveChangesAsync(CancellationToken);
    }

    private static Order Placed(string description, int day, params Board[] boards)
    {
        var order = TestData.NewOrder(description, boards);
        order.OrderDate = new DateTimeOffset(2026, 12, day, 8, 0, 0, TimeSpan.FromHours(5));
        return order;
    }

    private async Task<string[]> DescriptionsAsync(OrderQuery query)
    {
        await using var context = database.CreateContext();
        var page = await new OrderRepository(context).GetPageAsync(query, CancellationToken);
        return page.Items.Select(order => order.Description).ToArray();
    }

    [TestMethod]
    public async Task GetPageAsync_ByDefault_ReturnsTheNewestFirstWithBoardCounts()
    {
        await SeedAsync(Placed("old", 1, TestData.NewBoard()), Placed("new", 3, TestData.NewBoard(), TestData.NewBoard()), Placed("middle", 2));
        await using var context = database.CreateContext();

        var page = await new OrderRepository(context).GetPageAsync(new OrderQuery(), CancellationToken);

        CollectionAssert.AreEqual(new[] { "new", "middle", "old" }, page.Items.Select(order => order.Description).ToArray());
        CollectionAssert.AreEqual(new[] { 2, 0, 1 }, page.Items.Select(order => order.BoardCount).ToArray());
        Assert.AreEqual(TimeSpan.FromHours(5), page.Items[0].OrderDate.Offset);
        Assert.AreEqual((3, 1, 20), (page.TotalCount, page.Page, page.PageSize));
        Assert.IsEmpty(context.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task GetPageAsync_ReturnsOnlyTheRequestedPage()
    {
        await SeedAsync(Placed("a", 1), Placed("b", 2), Placed("c", 3));
        await using var context = database.CreateContext();

        var page = await new OrderRepository(context).GetPageAsync(new OrderQuery { Page = 2, PageSize = 2 }, CancellationToken);

        Assert.AreEqual("a", Assert.ContainsSingle(page.Items).Description);
        Assert.AreEqual(3, page.TotalCount);
    }

    [TestMethod]
    public async Task GetPageAsync_SortsByDescriptionOrBoardCount()
    {
        await SeedAsync(Placed("b", 1, TestData.NewBoard()), Placed("a", 2), Placed("c", 3, TestData.NewBoard(), TestData.NewBoard()));

        CollectionAssert.AreEqual(new[] { "a", "b", "c" }, await DescriptionsAsync(new OrderQuery { SortBy = OrderSortField.Description }));
        CollectionAssert.AreEqual(new[] { "c", "b", "a" }, await DescriptionsAsync(new OrderQuery { SortBy = OrderSortField.BoardCount, Descending = true }));
    }

    [TestMethod]
    public async Task GetPageAsync_SearchesTheDescriptionTreatingWildcardsAsText()
    {
        await SeedAsync(Placed("100% done", 1), Placed("100 boards", 2), Placed("other", 3));

        CollectionAssert.AreEqual(new[] { "100% done" }, await DescriptionsAsync(new OrderQuery { Search = "100%" }));
        CollectionAssert.AreEqual(new[] { "100 boards" }, await DescriptionsAsync(new OrderQuery { Search = "BOARD" }));
        Assert.IsEmpty(await DescriptionsAsync(new OrderQuery { Search = "_" }));
    }

    [TestMethod]
    public async Task GetPageAsync_FiltersByBoard()
    {
        var shared = TestData.NewBoard("Shared");
        await SeedAsync(Placed("with", 1, shared), Placed("without", 2, TestData.NewBoard()));

        CollectionAssert.AreEqual(new[] { "with" }, await DescriptionsAsync(new OrderQuery { BoardId = shared.Id }));
    }

    [TestMethod]
    public async Task GetSummaryAsync_ReturnsTheOrderOrNothing()
    {
        var order = Placed("one", 1, TestData.NewBoard());
        await SeedAsync(order);
        await using var context = database.CreateContext();
        var repository = new OrderRepository(context);

        Assert.AreEqual(1, (await repository.GetSummaryAsync(order.Id, CancellationToken))!.BoardCount);
        Assert.IsNull(await repository.GetSummaryAsync(Guid.CreateVersion7(), CancellationToken));
    }

    [TestMethod]
    public async Task LoadBoardsAsync_LoadsOnlyTheNamedLinksSoThatChangesLeaveTheOthers()
    {
        var kept = TestData.NewBoard("Kept");
        var removed = TestData.NewBoard("Removed");
        var untouched = TestData.NewBoard("Untouched");
        var order = Placed("order", 1, kept, removed, untouched);
        var added = TestData.NewBoard("Added");
        await SeedAsync(order, Placed("other", 2, added));

        await using (var context = database.CreateContext())
        {
            var repository = new OrderRepository(context);
            var tracked = (await repository.FindAsync(order.Id, CancellationToken))!;
            var toAdd = await context.Boards.Where(board => board.Id == added.Id || board.Id == kept.Id).ToListAsync(CancellationToken);

            await repository.LoadBoardsAsync(tracked, [added.Id, kept.Id, removed.Id], CancellationToken);

            CollectionAssert.AreEquivalent(new[] { "Kept", "Removed" }, tracked.Boards.Select(board => board.Description).ToArray());
            tracked.ChangeBoards(toAdd, [removed.Id]);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var read = database.CreateContext();
        var stored = await read.Orders.Include(entity => entity.Boards).SingleAsync(entity => entity.Id == order.Id, CancellationToken);
        CollectionAssert.AreEquivalent(new[] { "Kept", "Untouched", "Added" }, stored.Boards.Select(board => board.Description).ToArray());
        Assert.AreEqual(3, await new OrderRepository(read).CountBoardsAsync(order.Id, CancellationToken));
        Assert.AreEqual(4, await read.Boards.CountAsync(CancellationToken));
    }

    [TestMethod]
    public async Task Remove_OrderWithBoards_DeletesItsLinksButKeepsTheBoards()
    {
        var order = Placed("order", 1, TestData.NewBoard());
        await SeedAsync(order);

        await using (var context = database.CreateContext())
        {
            var repository = new OrderRepository(context);
            repository.Remove((await repository.FindAsync(order.Id, CancellationToken))!);
            await repository.SaveChangesAsync(CancellationToken);
        }

        await using var read = database.CreateContext();
        Assert.AreEqual(0, await read.Orders.CountAsync(CancellationToken));
        Assert.AreEqual(1, await read.Boards.CountAsync(CancellationToken));
    }
}
