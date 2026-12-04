using System.Net;
using System.Net.Http.Json;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class InUseProtectionFlowTests(TestContext testContext) : IDisposable
{
    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    [TestMethod]
    public async Task ComponentInBoardInOrder_CanOnlyBeDeletedOrderFirstThenBoardThenComponent()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken);
        var boardId = await client.CreateBoardAsync([componentId], CancellationToken);
        var orderId = await client.CreateOrderAsync([boardId], CancellationToken);

        Assert.AreEqual(HttpStatusCode.Conflict, await client.StatusOfAsync(HttpMethod.Delete, $"/api/components/{componentId}", CancellationToken));
        Assert.AreEqual(HttpStatusCode.Conflict, await client.StatusOfAsync(HttpMethod.Delete, $"/api/boards/{boardId}", CancellationToken));

        Assert.AreEqual(HttpStatusCode.NoContent, await client.StatusOfAsync(HttpMethod.Delete, $"/api/orders/{orderId}", CancellationToken));
        Assert.AreEqual(HttpStatusCode.Conflict, await client.StatusOfAsync(HttpMethod.Delete, $"/api/components/{componentId}", CancellationToken));

        Assert.AreEqual(HttpStatusCode.NoContent, await client.StatusOfAsync(HttpMethod.Delete, $"/api/boards/{boardId}", CancellationToken));
        Assert.AreEqual(HttpStatusCode.NoContent, await client.StatusOfAsync(HttpMethod.Delete, $"/api/components/{componentId}", CancellationToken));

        Assert.AreEqual(HttpStatusCode.NotFound, await client.StatusOfAsync(HttpMethod.Get, $"/api/components/{componentId}", CancellationToken));
    }

    [TestMethod]
    public async Task BoardSharedByTwoOrders_StaysProtectedUntilTheLastOrderLetsGo()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var january = await client.CreateOrderAsync([boardId], CancellationToken, "January");
        var february = await client.CreateOrderAsync([boardId], CancellationToken, "February");

        var both = await client.ConflictReasonsAsync($"/api/boards/{boardId}", CancellationToken);
        Assert.AreEqual(2, both.GetArrayLength());

        await client.StatusOfAsync(HttpMethod.Delete, $"/api/orders/{january}", CancellationToken);
        var remaining = await client.ConflictReasonsAsync($"/api/boards/{boardId}", CancellationToken);
        Assert.AreEqual(1, remaining.GetArrayLength());
        Assert.Contains(february.ToString(), remaining[0].GetString()!);

        await client.StatusOfAsync(HttpMethod.Delete, $"/api/orders/{february}", CancellationToken);
        Assert.AreEqual(HttpStatusCode.NoContent, await client.StatusOfAsync(HttpMethod.Delete, $"/api/boards/{boardId}", CancellationToken));
    }

    [TestMethod]
    public async Task ComponentSharedByTwoBoards_StaysProtectedUntilTheLastBoardLetsGo()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken);
        var front = await client.CreateBoardAsync([componentId], CancellationToken, "Front");
        var rear = await client.CreateBoardAsync([componentId], CancellationToken, "Rear");

        Assert.AreEqual(2, (await client.ConflictReasonsAsync($"/api/components/{componentId}", CancellationToken)).GetArrayLength());

        await client.StatusOfAsync(HttpMethod.Delete, $"/api/boards/{front}", CancellationToken);
        Assert.AreEqual(1, (await client.ConflictReasonsAsync($"/api/components/{componentId}", CancellationToken)).GetArrayLength());

        await client.StatusOfAsync(HttpMethod.Delete, $"/api/boards/{rear}", CancellationToken);
        Assert.AreEqual(HttpStatusCode.NoContent, await client.StatusOfAsync(HttpMethod.Delete, $"/api/components/{componentId}", CancellationToken));
    }

    [TestMethod]
    public async Task ReplacingASelection_ReleasesThePartSoItCanBeDeleted()
    {
        using var client = factory.CreateClient();
        var oldComponent = await client.CreateComponentAsync(CancellationToken, "Old");
        var newComponent = await client.CreateComponentAsync(CancellationToken, "New");
        var boardId = await client.CreateBoardAsync([oldComponent], CancellationToken);

        Assert.AreEqual(HttpStatusCode.Conflict, await client.StatusOfAsync(HttpMethod.Delete, $"/api/components/{oldComponent}", CancellationToken));

        using var update = await client.PutAsJsonAsync($"/api/boards/{boardId}", new { description = "Board", length = 1m, width = 1m, componentIds = new[] { newComponent } }, CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, update.StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, await client.StatusOfAsync(HttpMethod.Delete, $"/api/components/{oldComponent}", CancellationToken));
        Assert.AreEqual(HttpStatusCode.Conflict, await client.StatusOfAsync(HttpMethod.Delete, $"/api/components/{newComponent}", CancellationToken));
    }

    [TestMethod]
    public async Task SameBoardInTwoOrders_AppearsInBothFullTrees()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Shared", "Resistor");
        var january = await client.CreateOrderAsync([boardId], CancellationToken, "January");
        var february = await client.CreateOrderAsync([boardId], CancellationToken, "February");

        foreach (var orderId in new[] { january, february })
        {
            var order = await (await client.GetAsync($"/api/orders/{orderId}", CancellationToken)).ReadJsonAsync(CancellationToken);
            var board = Assert.ContainsSingle(order.GetProperty("boards").EnumerateArray());
            Assert.AreEqual(boardId, board.GetProperty("id").GetGuid());
            Assert.AreEqual("Resistor", Assert.ContainsSingle(board.GetProperty("components").EnumerateArray()).GetProperty("description").GetString());
        }
    }
}
