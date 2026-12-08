using System.Net;
using System.Text.Json;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class BoardsApiTests(TestContext testContext) : IDisposable
{
    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    [TestMethod]
    public async Task Post_BoardFromExistingComponents_Returns201WithIdAndLocationHeader()
    {
        using var client = factory.CreateClient();
        var resistor = await client.CreateComponentAsync(CancellationToken, "Resistor");
        var diode = await client.CreateComponentAsync(CancellationToken, "Diode");

        using var response = await client.PostAsJsonAsync("/api/boards", new { description = "Main", length = 120.5m, width = 80m, componentIds = new[] { resistor, diode } }, CancellationToken);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<IdResponse>(CancellationToken);
        Assert.AreEqual($"/api/boards/{body!.Id}", response.Headers.Location!.ToString());
    }

    [TestMethod]
    public async Task Post_NoComponents_Returns400NamingTheField()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/boards", new { description = "Main", length = 1m, width = 1m, componentIds = Array.Empty<Guid>() }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        var errors = (await response.ReadJsonAsync(CancellationToken)).GetProperty("errors");
        Assert.IsTrue(errors.TryGetProperty("ComponentIds", out _));
    }

    [TestMethod]
    public async Task Post_MissingComponentIds_Returns400()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostRawJsonAsync("/api/boards", """{"description":"Main","length":1,"width":1}""", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Post_DuplicateComponentIds_Returns400AndCreatesNothing()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken);

        using var response = await client.PostAsJsonAsync("/api/boards", new { description = "Main", length = 1m, width = 1m, componentIds = new[] { componentId, componentId } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        Assert.AreEqual(0, (await client.ItemsAsync("/api/boards", CancellationToken)).GetArrayLength());
    }

    [TestMethod]
    public async Task Post_UnknownComponent_Returns404NamingItAndCreatesNothing()
    {
        using var client = factory.CreateClient();
        var known = await client.CreateComponentAsync(CancellationToken);
        var unknown = Guid.CreateVersion7();

        using var response = await client.PostAsJsonAsync("/api/boards", new { description = "Main", length = 1m, width = 1m, componentIds = new[] { known, unknown } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
        var title = (await response.ReadJsonAsync(CancellationToken)).GetProperty("title").GetString()!;
        Assert.Contains(unknown.ToString(), title);
        Assert.DoesNotContain(known.ToString(), title);
        Assert.IsNull(response.Headers.Location);
        Assert.AreEqual(0, (await client.ItemsAsync("/api/boards", CancellationToken)).GetArrayLength());
    }

    [TestMethod]
    [DataRow("0")]
    [DataRow("-5")]
    [DataRow("1000000000000000")]
    public async Task Post_DimensionOutsideLimits_Returns400NamingTheField(string length)
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken);

        using var response = await client.PostRawJsonAsync("/api/boards", $$"""{"description":"Main","length":{{length}},"width":1,"componentIds":["{{componentId}}"]}""", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        var errors = (await response.ReadJsonAsync(CancellationToken)).GetProperty("errors");
        Assert.IsTrue(errors.TryGetProperty("Length", out _));
    }

    [TestMethod]
    public async Task Post_NumberSentAsString_Returns400BecauseNumbersAreStrict()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken);

        using var response = await client.PostRawJsonAsync("/api/boards", $$"""{"description":"Main","length":"10","width":1,"componentIds":["{{componentId}}"]}""", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Post_DescriptionLongerThanLimit_Returns400()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken);

        using var response = await client.PostAsJsonAsync("/api/boards", new { description = new string('a', DomainRules.DescriptionMaxLength + 1), length = 1m, width = 1m, componentIds = new[] { componentId } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Get_ExistingBoard_ReturnsItsComponentCountAndNoComponents()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Main", "Resistor");

        var json = await client.GetElementAsync($"/api/boards/{boardId}", CancellationToken);

        Assert.AreEqual("Main", json.GetProperty("description").GetString());
        Assert.AreEqual(1, json.GetProperty("componentCount").GetInt32());
        Assert.IsFalse(json.TryGetProperty("components", out _));
        CollectionAssert.AreEqual(new[] { "Resistor" }, await client.DescriptionsAsync($"/api/components?boardId={boardId}", CancellationToken));
    }

    [TestMethod]
    public async Task Get_UnknownBoard_Returns404Problem()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/boards/{Guid.CreateVersion7()}", CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task GetAll_FiltersByOrderAndByComponentAndPages()
    {
        using var client = factory.CreateClient();
        var resistor = await client.CreateComponentAsync(CancellationToken, "Resistor");
        var front = await client.CreateBoardAsync([resistor], CancellationToken, "Front");
        await client.CreateBoardWithNewComponentAsync(CancellationToken, "Rear");
        var order = await client.CreateOrderAsync([front], CancellationToken);

        CollectionAssert.AreEqual(new[] { "Front" }, await client.DescriptionsAsync($"/api/boards?orderId={order}", CancellationToken));
        CollectionAssert.AreEqual(new[] { "Front" }, await client.DescriptionsAsync($"/api/boards?componentId={resistor}", CancellationToken));
        var page = await client.GetElementAsync("/api/boards?page=2&pageSize=1", CancellationToken);
        Assert.AreEqual(2, page.GetProperty("totalCount").GetInt32());
        Assert.AreEqual("Rear", Assert.ContainsSingle(page.GetProperty("items").EnumerateArray()).GetProperty("description").GetString());
    }

    [TestMethod]
    [DataRow("pageSize=101", "PageSize")]
    [DataRow("page=0", "Page")]
    [DataRow("sortBy=99", "SortBy")]
    public async Task GetAll_WithAnInvalidPagingValue_Returns400NamingIt(string query, string field)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/boards?{query}", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        Assert.IsTrue((await response.ReadJsonAsync(CancellationToken)).GetProperty("errors").TryGetProperty(field, out _));
    }

    [TestMethod]
    public async Task GetAll_FilterWithInvalidGuid_Returns400()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/boards?orderId=not-a-guid", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Put_ExistingBoard_AddsAndRemovesComponentsAndLeavesTheRest()
    {
        using var client = factory.CreateClient();
        var kept = await client.CreateComponentAsync(CancellationToken, "Kept");
        var removed = await client.CreateComponentAsync(CancellationToken, "Removed");
        var added = await client.CreateComponentAsync(CancellationToken, "Added");
        var boardId = await client.CreateBoardAsync([kept, removed], CancellationToken);

        using var response = await client.PutAsJsonAsync($"/api/boards/{boardId}", new { description = "New", length = 200m, width = 90.5m, addComponentIds = new[] { added }, removeComponentIds = new[] { removed } }, CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        CollectionAssert.AreEqual(new[] { "Added", "Kept" }, await client.DescriptionsAsync($"/api/components?boardId={boardId}", CancellationToken));
        Assert.AreEqual(HttpStatusCode.NoContent, await client.StatusOfAsync(HttpMethod.Delete, $"/api/components/{removed}", CancellationToken));
    }

    [TestMethod]
    public async Task Put_RemovingTheOnlyComponent_Returns400AndKeepsTheBoardAsItWas()
    {
        using var client = factory.CreateClient();
        var only = await client.CreateComponentAsync(CancellationToken);
        var boardId = await client.CreateBoardAsync([only], CancellationToken);

        using var response = await client.PutAsJsonAsync($"/api/boards/{boardId}", new { description = "New", length = 1m, width = 1m, removeComponentIds = new[] { only } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        var board = await client.GetElementAsync($"/api/boards/{boardId}", CancellationToken);
        Assert.AreEqual("Board", board.GetProperty("description").GetString());
        Assert.AreEqual(1, board.GetProperty("componentCount").GetInt32());
    }

    [TestMethod]
    public async Task Put_AddingAnUnknownComponent_Returns404AndKeepsTheBoardAsItWas()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);

        using var response = await client.PutAsJsonAsync($"/api/boards/{boardId}", new { description = "New", length = 1m, width = 1m, addComponentIds = new[] { Guid.CreateVersion7() } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
        Assert.AreEqual("Board", (await client.GetElementAsync($"/api/boards/{boardId}", CancellationToken)).GetProperty("description").GetString());
    }

    [TestMethod]
    public async Task Put_UnknownBoard_Returns404Problem()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken);

        using var response = await client.PutAsJsonAsync($"/api/boards/{Guid.CreateVersion7()}", new { description = "New", length = 1m, width = 1m, componentIds = new[] { componentId } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task Delete_BoardUsedByOrders_Returns409WithoutListingTheOrders()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var orderId = await client.CreateOrderAsync([boardId], CancellationToken, "Secret batch");

        using var response = await client.DeleteAsync($"/api/boards/{boardId}", CancellationToken);

        response.AssertProblem(HttpStatusCode.Conflict);
        var json = await response.ReadJsonAsync(CancellationToken);
        Assert.AreEqual("The board cannot be deleted because it is used by orders.", json.GetProperty("title").GetString());
        Assert.IsFalse(json.TryGetProperty("reasons", out _));
        Assert.DoesNotContain(orderId.ToString(), json.GetRawText());
        Assert.DoesNotContain("Secret batch", json.GetRawText());
    }

    [TestMethod]
    public async Task Delete_BoardNoOrderUses_Returns204AndKeepsItsComponents()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken);
        var boardId = await client.CreateBoardAsync([componentId], CancellationToken);

        using var response = await client.DeleteAsync($"/api/boards/{boardId}", CancellationToken);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await client.GetAsync($"/api/boards/{boardId}", CancellationToken)).StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, (await client.GetAsync($"/api/components/{componentId}", CancellationToken)).StatusCode);
    }

    [TestMethod]
    public async Task Delete_UnknownBoard_Returns404Problem()
    {
        using var client = factory.CreateClient();

        using var response = await client.DeleteAsync($"/api/boards/{Guid.CreateVersion7()}", CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
    }

    private static string[] Descriptions(JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetProperty("description").GetString()!).ToArray();
}
