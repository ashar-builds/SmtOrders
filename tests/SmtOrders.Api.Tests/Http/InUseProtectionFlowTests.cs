using System.Net;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class InUseProtectionFlowTests(TestContext testContext) : IDisposable
{
    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    private Task<HttpStatusCode> DeleteAsync(HttpClient client, string url) => client.StatusOfAsync(HttpMethod.Delete, url, CancellationToken);

    [TestMethod]
    public async Task BoardSharedByTwoOrders_StaysProtectedUntilTheLastOrderLetsGo()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var first = await client.CreateOrderAsync([boardId], CancellationToken);
        var second = await client.CreateOrderAsync([boardId], CancellationToken);

        Assert.AreEqual(HttpStatusCode.Conflict, await DeleteAsync(client, $"/api/boards/{boardId}"));
        Assert.AreEqual(HttpStatusCode.NoContent, await DeleteAsync(client, $"/api/orders/{first}"));
        Assert.AreEqual(HttpStatusCode.Conflict, await DeleteAsync(client, $"/api/boards/{boardId}"));
        Assert.AreEqual(HttpStatusCode.NoContent, await DeleteAsync(client, $"/api/orders/{second}"));
        Assert.AreEqual(HttpStatusCode.NoContent, await DeleteAsync(client, $"/api/boards/{boardId}"));
    }

    [TestMethod]
    public async Task RemovingAPartFromItsOwner_ReleasesItSoItCanBeDeleted()
    {
        using var client = factory.CreateClient();
        var oldComponent = await client.CreateComponentAsync(CancellationToken);
        var newComponent = await client.CreateComponentAsync(CancellationToken);
        var boardId = await client.CreateBoardAsync([oldComponent], CancellationToken);
        Assert.AreEqual(HttpStatusCode.Conflict, await DeleteAsync(client, $"/api/components/{oldComponent}"));

        using var update = await client.PutAsJsonAsync($"/api/boards/{boardId}", new { description = "Board", length = 1m, width = 1m, addComponentIds = new[] { newComponent }, removeComponentIds = new[] { oldComponent } }, CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, update.StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, await DeleteAsync(client, $"/api/components/{oldComponent}"));
    }
}
