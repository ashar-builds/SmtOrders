using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Boards;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class BoardRepositoryTests(TestContext testContext) : IDisposable
{
    private readonly SqliteTestDatabase database = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => database.Dispose();

    private async Task SeedAsync(params object[] entities)
    {
        await using var context = database.CreateContext();
        context.AddRange(entities);
        await context.SaveChangesAsync(CancellationToken);
    }

    private async Task<string[]> DescriptionsAsync(BoardQuery query)
    {
        await using var context = database.CreateContext();
        var page = await new BoardRepository(context).GetPageAsync(query, CancellationToken);
        return page.Items.Select(board => board.Description).ToArray();
    }

    [TestMethod]
    public async Task GetPageAsync_SortsFiltersAndCounts()
    {
        var part = TestData.NewComponent();
        var alpha = TestData.NewBoard("alpha", part, TestData.NewComponent());
        var beta = TestData.NewBoard("beta", TestData.NewComponent());
        beta.Length = 5m;
        var order = TestData.NewOrder("order", beta);
        await SeedAsync(alpha, beta, order);

        CollectionAssert.AreEqual(new[] { "alpha", "beta" }, await DescriptionsAsync(new BoardQuery()));
        CollectionAssert.AreEqual(new[] { "beta", "alpha" }, await DescriptionsAsync(new BoardQuery { SortBy = BoardSortField.Length }));
        CollectionAssert.AreEqual(new[] { "alpha", "beta" }, await DescriptionsAsync(new BoardQuery { SortBy = BoardSortField.ComponentCount, Descending = true }));
        CollectionAssert.AreEqual(new[] { "alpha" }, await DescriptionsAsync(new BoardQuery { ComponentId = part.Id }));
        CollectionAssert.AreEqual(new[] { "beta" }, await DescriptionsAsync(new BoardQuery { OrderId = order.Id }));
        CollectionAssert.AreEqual(new[] { "beta" }, await DescriptionsAsync(new BoardQuery { Search = "BET" }));

        await using var context = database.CreateContext();
        var summary = await new BoardRepository(context).GetSummaryAsync(alpha.Id, CancellationToken);
        Assert.AreEqual(2, summary!.ComponentCount);
    }

    [TestMethod]
    public async Task IsUsedByAnOrderAsync_IsTrueOnlyForABoardInAnOrder()
    {
        var used = TestData.NewBoard();
        var free = TestData.NewBoard();
        await SeedAsync(TestData.NewOrder("order", used), free);
        await using var context = database.CreateContext();
        var repository = new BoardRepository(context);

        Assert.IsTrue(await repository.IsUsedByAnOrderAsync(used.Id, CancellationToken));
        Assert.IsFalse(await repository.IsUsedByAnOrderAsync(free.Id, CancellationToken));
        Assert.IsEmpty(context.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task LoadComponentsAsync_LoadsOnlyTheNamedLinks()
    {
        var first = TestData.NewComponent("first");
        var board = TestData.NewBoard("board", first, TestData.NewComponent("second"));
        await SeedAsync(board);
        await using var context = database.CreateContext();
        var repository = new BoardRepository(context);
        var tracked = (await repository.FindAsync(board.Id, CancellationToken))!;

        await repository.LoadComponentsAsync(tracked, [first.Id], CancellationToken);
        tracked.ChangeComponents([], [first.Id]);
        await repository.SaveChangesAsync(CancellationToken);

        Assert.AreEqual(1, await repository.CountComponentsAsync(board.Id, CancellationToken));
        Assert.AreEqual(2, await context.Components.CountAsync(CancellationToken));
    }

    [TestMethod]
    public async Task Remove_BoardInAnOrder_IsRefusedByTheDatabase()
    {
        var board = TestData.NewBoard();
        await SeedAsync(TestData.NewOrder("order", board));
        await using var context = database.CreateContext();
        var repository = new BoardRepository(context);

        repository.Remove((await repository.FindAsync(board.Id, CancellationToken))!);

        await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync(CancellationToken));
    }
}
