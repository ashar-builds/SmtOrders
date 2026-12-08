using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Features.Components;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Components;

namespace SmtOrders.Api.Tests.Features.Components;

[TestClass]
public sealed class ComponentRepositoryTests(TestContext testContext) : IDisposable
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

    private async Task<string[]> DescriptionsAsync(ComponentQuery query)
    {
        await using var context = database.CreateContext();
        var page = await new ComponentRepository(context).GetPageAsync(query, CancellationToken);
        return page.Items.Select(component => component.Description).ToArray();
    }

    [TestMethod]
    public async Task GetPageAsync_SortsSearchesFiltersAndPages()
    {
        var resistor = TestData.NewComponent("resistor", 50);
        var diode = TestData.NewComponent("diode", 5);
        var board = TestData.NewBoard("board", resistor);
        await SeedAsync(board, diode);

        CollectionAssert.AreEqual(new[] { "diode", "resistor" }, await DescriptionsAsync(new ComponentQuery()));
        CollectionAssert.AreEqual(new[] { "resistor", "diode" }, await DescriptionsAsync(new ComponentQuery { SortBy = ComponentSortField.Quantity, Descending = true }));
        CollectionAssert.AreEqual(new[] { "diode" }, await DescriptionsAsync(new ComponentQuery { Search = "DIO" }));
        CollectionAssert.AreEqual(new[] { "resistor" }, await DescriptionsAsync(new ComponentQuery { BoardId = board.Id }));
        CollectionAssert.AreEqual(new[] { "resistor" }, await DescriptionsAsync(new ComponentQuery { Page = 2, PageSize = 1 }));
    }

    [TestMethod]
    public async Task IsUsedByABoardAsync_AndGetSummaryAsync()
    {
        var used = TestData.NewComponent("used");
        var free = TestData.NewComponent("free");
        await SeedAsync(TestData.NewBoard("board", used), free);
        await using var context = database.CreateContext();
        var repository = new ComponentRepository(context);

        Assert.IsTrue(await repository.IsUsedByABoardAsync(used.Id, CancellationToken));
        Assert.IsFalse(await repository.IsUsedByABoardAsync(free.Id, CancellationToken));
        Assert.AreEqual("free", (await repository.GetSummaryAsync(free.Id, CancellationToken))!.Description);
        Assert.IsNull(await repository.GetSummaryAsync(Guid.CreateVersion7(), CancellationToken));
        Assert.IsEmpty(context.ChangeTracker.Entries());
    }

    [TestMethod]
    public async Task Remove_ComponentOnABoard_IsRefusedByTheDatabase()
    {
        var component = TestData.NewComponent();
        await SeedAsync(TestData.NewBoard("board", component));
        await using var context = database.CreateContext();
        var repository = new ComponentRepository(context);

        repository.Remove((await repository.FindAsync(component.Id, CancellationToken))!);

        await Assert.ThrowsAsync<DbUpdateException>(() => repository.SaveChangesAsync(CancellationToken));
    }
}
