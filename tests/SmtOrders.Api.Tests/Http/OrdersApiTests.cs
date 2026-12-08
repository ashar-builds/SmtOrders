using System.Net;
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
    public async Task Get_LocationOfCreatedOrder_ReturnsTheOrderWithItsBoardCount()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var id = await client.CreateOrderAsync([boardId], CancellationToken, "Batch");

        var json = await client.GetElementAsync($"/api/orders/{id}", CancellationToken);

        Assert.AreEqual("Batch", json.GetProperty("description").GetString());
        Assert.AreEqual(1, json.GetProperty("boardCount").GetInt32());
        Assert.IsFalse(json.TryGetProperty("boards", out _));
    }

    [TestMethod]
    public async Task Get_BoardsAndComponents_AreFetchedLevelByLevel()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Main", "Resistor");
        var orderId = await client.CreateOrderAsync([boardId], CancellationToken);

        CollectionAssert.AreEqual(new[] { "Main" }, await client.DescriptionsAsync($"/api/boards?orderId={orderId}", CancellationToken));
        CollectionAssert.AreEqual(new[] { "Resistor" }, await client.DescriptionsAsync($"/api/components?boardId={boardId}", CancellationToken));
    }

    [TestMethod]
    public async Task GetAll_SortsSearchesAndFiltersByBoard()
    {
        using var client = factory.CreateClient();
        var shared = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var other = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        await client.CreateOrderAsync([shared], CancellationToken, "alpha");
        await client.CreateOrderAsync([shared, other], CancellationToken, "beta");

        CollectionAssert.AreEqual(new[] { "beta", "alpha" }, await client.DescriptionsAsync("/api/orders?sortBy=boardCount&descending=true", CancellationToken));
        CollectionAssert.AreEqual(new[] { "alpha", "beta" }, await client.DescriptionsAsync($"/api/orders?boardId={shared}&sortBy=description", CancellationToken));
        CollectionAssert.AreEqual(new[] { "beta" }, await client.DescriptionsAsync($"/api/orders?boardId={other}", CancellationToken));
        CollectionAssert.AreEqual(new[] { "alpha" }, await client.DescriptionsAsync("/api/orders?search=ALP", CancellationToken));
    }

    [TestMethod]
    public async Task GetAll_WithoutOrders_ReturnsAnEmptyFirstPage()
    {
        using var client = factory.CreateClient();

        var page = await client.GetElementAsync("/api/orders", CancellationToken);

        Assert.AreEqual(0, page.GetProperty("items").GetArrayLength());
        Assert.AreEqual(0, page.GetProperty("totalCount").GetInt32());
        Assert.AreEqual(20, page.GetProperty("pageSize").GetInt32());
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
        Assert.AreEqual(0, (await client.ItemsAsync("/api/orders", CancellationToken)).GetArrayLength());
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
        Assert.AreEqual(0, (await client.ItemsAsync("/api/orders", CancellationToken)).GetArrayLength());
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
    public async Task Put_ExistingOrder_AddsAndRemovesBoards()
    {
        using var client = factory.CreateClient();
        var removed = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Removed");
        var added = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Added");
        var id = await client.CreateOrderAsync([removed], CancellationToken);

        using var response = await client.PutAsJsonAsync($"/api/orders/{id}", new { description = "New", orderDate = ApiClientExtensions.SampleDate, addBoardIds = new[] { added }, removeBoardIds = new[] { removed } }, CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        CollectionAssert.AreEqual(new[] { "Added" }, await client.DescriptionsAsync($"/api/boards?orderId={id}", CancellationToken));
        Assert.AreEqual(HttpStatusCode.OK, (await client.GetAsync($"/api/boards/{removed}", CancellationToken)).StatusCode);
    }

    [TestMethod]
    public async Task Put_RemovingTheOnlyBoard_Returns400AndKeepsTheOrderAsItWas()
    {
        using var client = factory.CreateClient();
        var only = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var id = await client.CreateOrderAsync([only], CancellationToken);

        using var response = await client.PutAsJsonAsync($"/api/orders/{id}", new { description = "New", orderDate = ApiClientExtensions.SampleDate, removeBoardIds = new[] { only } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        Assert.AreEqual(1, (await client.GetElementAsync($"/api/orders/{id}", CancellationToken)).GetProperty("boardCount").GetInt32());
    }

    [TestMethod]
    public async Task Put_AddingAnUnknownBoard_Returns404AndKeepsTheOrderAsItWas()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var id = await client.CreateOrderAsync([boardId], CancellationToken);

        using var response = await client.PutAsJsonAsync($"/api/orders/{id}", new { description = "New", orderDate = ApiClientExtensions.SampleDate, addBoardIds = new[] { Guid.CreateVersion7() } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
        Assert.AreEqual("Order", (await client.GetElementAsync($"/api/orders/{id}", CancellationToken)).GetProperty("description").GetString());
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
}
