using System.Net;
using System.Net.Http.Json;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class InputValidationApiTests(TestContext testContext) : IDisposable
{
    private const string EmptyId = "00000000-0000-0000-0000-000000000000";

    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    [TestMethod]
    [DataRow("orders")]
    [DataRow("boards")]
    [DataRow("components")]
    public async Task Get_EmptyIdInRoute_Returns400NamingTheField(string resource)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/{resource}/{EmptyId}", CancellationToken);

        await AssertEmptyIdRejectedAsync(response, "id");
    }

    [TestMethod]
    [DataRow("orders")]
    [DataRow("boards")]
    [DataRow("components")]
    public async Task Delete_EmptyIdInRoute_Returns400NamingTheField(string resource)
    {
        using var client = factory.CreateClient();

        using var response = await client.DeleteAsync($"/api/{resource}/{EmptyId}", CancellationToken);

        await AssertEmptyIdRejectedAsync(response, "id");
    }

    [TestMethod]
    public async Task Put_EmptyIdInRoute_Returns400ForEveryResource()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken);
        var boardId = await client.CreateBoardAsync([componentId], CancellationToken);

        using var order = await client.PutAsJsonAsync($"/api/orders/{EmptyId}", new { description = "x", orderDate = ApiClientExtensions.SampleDate, boardIds = new[] { boardId } }, CancellationToken);
        using var board = await client.PutAsJsonAsync($"/api/boards/{EmptyId}", new { description = "x", length = 1m, width = 1m, componentIds = new[] { componentId } }, CancellationToken);
        using var component = await client.PutAsJsonAsync($"/api/components/{EmptyId}", new { description = "x", quantity = 1 }, CancellationToken);

        await AssertEmptyIdRejectedAsync(order, "id");
        await AssertEmptyIdRejectedAsync(board, "id");
        await AssertEmptyIdRejectedAsync(component, "id");
    }

    [TestMethod]
    public async Task GetBoards_EmptyOrderFilter_Returns400NamingTheField()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/boards?orderId={EmptyId}", CancellationToken);

        await AssertEmptyIdRejectedAsync(response, "orderId");
    }

    [TestMethod]
    public async Task GetComponents_EmptyBoardFilter_Returns400NamingTheField()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/components?boardId={EmptyId}", CancellationToken);

        await AssertEmptyIdRejectedAsync(response, "boardId");
    }

    [TestMethod]
    public async Task GetBoards_WithoutFilter_StillWorks()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/boards", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task PostOrder_EmptyIdInSelection_Returns400NamingTheField()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/orders", new { description = "Batch", orderDate = ApiClientExtensions.SampleDate, boardIds = new[] { Guid.Empty } }, CancellationToken);

        await AssertEmptyIdRejectedAsync(response, "BoardIds");
    }

    [TestMethod]
    public async Task PostBoard_EmptyIdInSelection_Returns400NamingTheField()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/boards", new { description = "Board", length = 1m, width = 1m, componentIds = new[] { Guid.Empty } }, CancellationToken);

        await AssertEmptyIdRejectedAsync(response, "ComponentIds");
    }

    private async Task AssertEmptyIdRejectedAsync(HttpResponseMessage response, string field)
    {
        response.AssertProblem(HttpStatusCode.BadRequest);
        var errors = (await response.ReadJsonAsync(CancellationToken)).GetProperty("errors");
        Assert.IsTrue(errors.TryGetProperty(field, out var messages), $"errors should name {field}");
        Assert.Contains("empty id", messages[0].GetString()!);
    }
}
