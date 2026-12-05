using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class OrdersApiTests(TestContext testContext) : IDisposable
{
    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    [TestMethod]
    public async Task Post_OrderFromExistingBoards_Returns201WithIdAndLocationHeader()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);

        using var response = await client.PostAsJsonAsync("/api/orders", new { description = "Batch 42", orderDate = ApiClientExtensions.SampleDate, boardIds = new[] { boardId } }, CancellationToken);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<IdResponse>(CancellationToken);
        Assert.AreEqual(7, body!.Id.Version);
        Assert.AreEqual($"/api/orders/{body.Id}", response.Headers.Location!.ToString());
    }

    [TestMethod]
    public async Task Get_LocationOfCreatedOrder_ReturnsTheOrderWithItsBoards()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Main board");
        var id = await client.CreateOrderAsync([boardId], CancellationToken, "Batch 42");

        using var response = await client.GetAsync($"/api/orders/{id}", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var json = await response.ReadJsonAsync(CancellationToken);
        Assert.AreEqual(id, json.GetProperty("id").GetGuid());
        Assert.AreEqual("Batch 42", json.GetProperty("description").GetString());
        Assert.AreEqual(ApiClientExtensions.SampleDate, json.GetProperty("orderDate").GetDateTimeOffset());
        Assert.AreEqual(boardId, Assert.ContainsSingle(json.GetProperty("boards").EnumerateArray()).GetProperty("id").GetGuid());
    }

    [TestMethod]
    public async Task Get_OrderWithBoardsAndComponents_ReturnsTheFullTree()
    {
        using var client = factory.CreateClient();
        var resistor = await client.CreateComponentAsync(CancellationToken, "Resistor", 25);
        var boardId = await client.CreateBoardAsync([resistor], CancellationToken, "Main board");
        var orderId = await client.CreateOrderAsync([boardId], CancellationToken);

        using var response = await client.GetAsync($"/api/orders/{orderId}", CancellationToken);

        var json = await response.ReadJsonAsync(CancellationToken);
        var board = Assert.ContainsSingle(json.GetProperty("boards").EnumerateArray());
        Assert.AreEqual(100.5m, board.GetProperty("length").GetDecimal());
        var component = Assert.ContainsSingle(board.GetProperty("components").EnumerateArray());
        Assert.AreEqual(resistor, component.GetProperty("id").GetGuid());
        Assert.AreEqual(25, component.GetProperty("quantity").GetInt32());
    }

    [TestMethod]
    public async Task GetAll_BoardSharedByTwoOrders_AppearsInBoth()
    {
        using var client = factory.CreateClient();
        var shared = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Shared");
        var own = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Own", "Other");
        var first = await client.CreateOrderAsync([shared], CancellationToken, "First");
        var second = await client.CreateOrderAsync([shared, own], CancellationToken, "Second");

        using var response = await client.GetAsync("/api/orders", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var orders = (await response.ReadJsonAsync(CancellationToken)).EnumerateArray().ToList();
        Assert.HasCount(2, orders);
        Assert.AreEqual(1, orders.Single(order => order.GetProperty("id").GetGuid() == first).GetProperty("boards").GetArrayLength());
        Assert.AreEqual(2, orders.Single(order => order.GetProperty("id").GetGuid() == second).GetProperty("boards").GetArrayLength());
    }

    [TestMethod]
    public async Task GetAll_WithoutOrders_ReturnsEmptyArray()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/orders", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(0, (await response.ReadJsonAsync(CancellationToken)).GetArrayLength());
    }

    [TestMethod]
    public async Task Get_UnknownOrder_Returns404Problem()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/orders/{Guid.CreateVersion7()}", CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
        var json = await response.ReadJsonAsync(CancellationToken);
        Assert.Contains("was not found", json.GetProperty("title").GetString()!);
    }

    [TestMethod]
    public async Task Get_IdThatIsNotAGuid_Returns404()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/orders/not-a-guid", CancellationToken);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public async Task Post_BlankDescription_Returns400WithFieldError(string description)
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);

        using var response = await client.PostAsJsonAsync("/api/orders", new { description, orderDate = ApiClientExtensions.SampleDate, boardIds = new[] { boardId } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        var errors = (await response.ReadJsonAsync(CancellationToken)).GetProperty("errors");
        Assert.IsTrue(errors.TryGetProperty("Description", out _));
    }

    [TestMethod]
    public async Task Post_DescriptionLongerThanLimit_Returns400()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var description = new string('a', DomainRules.DescriptionMaxLength + 1);

        using var response = await client.PostAsJsonAsync("/api/orders", new { description, orderDate = ApiClientExtensions.SampleDate, boardIds = new[] { boardId } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Post_NoBoards_Returns400NamingTheField()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/orders", new { description = "Batch", orderDate = ApiClientExtensions.SampleDate, boardIds = Array.Empty<Guid>() }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        var errors = (await response.ReadJsonAsync(CancellationToken)).GetProperty("errors");
        Assert.IsTrue(errors.TryGetProperty("BoardIds", out _));
    }

    [TestMethod]
    public async Task Post_MissingBoardIds_Returns400()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostRawJsonAsync("/api/orders", """{"description":"Batch","orderDate":"2026-12-04T08:00:00+00:00"}""", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Post_DuplicateBoardIds_Returns400AndCreatesNothing()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);

        using var response = await client.PostAsJsonAsync("/api/orders", new { description = "Batch", orderDate = ApiClientExtensions.SampleDate, boardIds = new[] { boardId, boardId } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        Assert.AreEqual(0, (await (await client.GetAsync("/api/orders", CancellationToken)).ReadJsonAsync(CancellationToken)).GetArrayLength());
    }

    [TestMethod]
    public async Task Post_UnknownBoard_Returns404NamingItAndCreatesNothing()
    {
        using var client = factory.CreateClient();
        var known = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var unknown = Guid.CreateVersion7();

        using var response = await client.PostAsJsonAsync("/api/orders", new { description = "Batch", orderDate = ApiClientExtensions.SampleDate, boardIds = new[] { known, unknown } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
        var title = (await response.ReadJsonAsync(CancellationToken)).GetProperty("title").GetString()!;
        Assert.Contains(unknown.ToString(), title);
        Assert.DoesNotContain(known.ToString(), title);
        Assert.IsNull(response.Headers.Location);
        Assert.AreEqual(0, (await (await client.GetAsync("/api/orders", CancellationToken)).ReadJsonAsync(CancellationToken)).GetArrayLength());
    }

    [TestMethod]
    public async Task Post_MissingOrderDate_Returns400()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);

        using var response = await client.PostRawJsonAsync("/api/orders", $$"""{"description":"Batch","boardIds":["{{boardId}}"]}""", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Post_PascalCasePropertyNames_Returns400BecauseNamesAreCaseSensitive()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);

        using var response = await client.PostRawJsonAsync("/api/orders", $$"""{"Description":"Batch","OrderDate":"2026-12-04T08:00:00+00:00","BoardIds":["{{boardId}}"]}""", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Post_DuplicatePropertyNames_Returns400()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);

        using var response = await client.PostRawJsonAsync("/api/orders", $$"""{"description":"a","description":"b","orderDate":"2026-12-04T08:00:00+00:00","boardIds":["{{boardId}}"]}""", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Put_ExistingOrder_ReplacesBoardsAndReleasesTheOldOnes()
    {
        using var client = factory.CreateClient();
        var kept = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Kept", "C1");
        var released = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Released", "C2");
        var added = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Added", "C3");
        var id = await client.CreateOrderAsync([kept, released], CancellationToken, "Old");
        var newDate = ApiClientExtensions.SampleDate.AddDays(3);

        using var response = await client.PutAsJsonAsync($"/api/orders/{id}", new { description = "New", orderDate = newDate, boardIds = new[] { kept, added } }, CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(id, (await response.Content.ReadFromJsonAsync<IdResponse>(CancellationToken))!.Id);
        var stored = await (await client.GetAsync($"/api/orders/{id}", CancellationToken)).ReadJsonAsync(CancellationToken);
        Assert.AreEqual("New", stored.GetProperty("description").GetString());
        Assert.AreEqual(newDate, stored.GetProperty("orderDate").GetDateTimeOffset());
        CollectionAssert.AreEquivalent(new[] { "Kept", "Added" }, BoardDescriptions(stored));
        Assert.AreEqual(HttpStatusCode.OK, (await client.GetAsync($"/api/boards/{released}", CancellationToken)).StatusCode);
        Assert.AreEqual(HttpStatusCode.NoContent, await client.StatusOfAsync(HttpMethod.Delete, $"/api/boards/{released}", CancellationToken));
    }

    [TestMethod]
    public async Task Put_NoBoards_Returns400AndKeepsTheOrderAsItWas()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var id = await client.CreateOrderAsync([boardId], CancellationToken, "Old");

        using var response = await client.PutAsJsonAsync($"/api/orders/{id}", new { description = "New", orderDate = ApiClientExtensions.SampleDate, boardIds = Array.Empty<Guid>() }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        var stored = await (await client.GetAsync($"/api/orders/{id}", CancellationToken)).ReadJsonAsync(CancellationToken);
        Assert.AreEqual("Old", stored.GetProperty("description").GetString());
        Assert.AreEqual(1, stored.GetProperty("boards").GetArrayLength());
    }

    [TestMethod]
    public async Task Put_UnknownBoard_Returns404AndKeepsTheOrderAsItWas()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var id = await client.CreateOrderAsync([boardId], CancellationToken, "Old");

        using var response = await client.PutAsJsonAsync($"/api/orders/{id}", new { description = "New", orderDate = ApiClientExtensions.SampleDate, boardIds = new[] { Guid.CreateVersion7() } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
        var stored = await (await client.GetAsync($"/api/orders/{id}", CancellationToken)).ReadJsonAsync(CancellationToken);
        Assert.AreEqual("Old", stored.GetProperty("description").GetString());
    }

    [TestMethod]
    public async Task Put_UnknownOrder_Returns404Problem()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);

        using var response = await client.PutAsJsonAsync($"/api/orders/{Guid.CreateVersion7()}", new { description = "New", orderDate = ApiClientExtensions.SampleDate, boardIds = new[] { boardId } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task Put_BlankDescription_Returns400()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var id = await client.CreateOrderAsync([boardId], CancellationToken);

        using var response = await client.PutAsJsonAsync($"/api/orders/{id}", new { description = "", orderDate = ApiClientExtensions.SampleDate, boardIds = new[] { boardId } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Delete_OrderWithBoards_Returns204AndTheBoardsRemain()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var id = await client.CreateOrderAsync([boardId], CancellationToken);

        using var response = await client.DeleteAsync($"/api/orders/{id}", CancellationToken);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.AreEqual(0, (await response.Content.ReadAsByteArrayAsync(CancellationToken)).Length);
        Assert.AreEqual(HttpStatusCode.NotFound, (await client.GetAsync($"/api/orders/{id}", CancellationToken)).StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, (await client.GetAsync($"/api/boards/{boardId}", CancellationToken)).StatusCode);
    }

    [TestMethod]
    public async Task Delete_UnknownOrder_Returns404Problem()
    {
        using var client = factory.CreateClient();

        using var response = await client.DeleteAsync($"/api/orders/{Guid.CreateVersion7()}", CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
    }

    private static string[] BoardDescriptions(JsonElement order) =>
        order.GetProperty("boards").EnumerateArray().Select(board => board.GetProperty("description").GetString()!).ToArray();
}
