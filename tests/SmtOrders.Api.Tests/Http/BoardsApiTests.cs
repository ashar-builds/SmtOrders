using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SmtOrders.Api.Domain;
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
        Assert.AreEqual(0, (await (await client.GetAsync("/api/boards", CancellationToken)).ReadJsonAsync(CancellationToken)).GetArrayLength());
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
        Assert.AreEqual(0, (await (await client.GetAsync("/api/boards", CancellationToken)).ReadJsonAsync(CancellationToken)).GetArrayLength());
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
    public async Task Get_ExistingBoard_ReturnsBoardWithItsComponentsAndNoParentFields()
    {
        using var client = factory.CreateClient();
        var resistor = await client.CreateComponentAsync(CancellationToken, "Resistor", 5);
        var boardId = await client.CreateBoardAsync([resistor], CancellationToken, "Main");

        using var response = await client.GetAsync($"/api/boards/{boardId}", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var json = await response.ReadJsonAsync(CancellationToken);
        Assert.AreEqual(100.5m, json.GetProperty("length").GetDecimal());
        Assert.AreEqual(50.25m, json.GetProperty("width").GetDecimal());
        Assert.IsFalse(json.TryGetProperty("orderId", out _));
        var component = Assert.ContainsSingle(json.GetProperty("components").EnumerateArray());
        Assert.AreEqual("Resistor", component.GetProperty("description").GetString());
        Assert.AreEqual(5, component.GetProperty("quantity").GetInt32());
    }

    [TestMethod]
    public async Task Get_UnknownBoard_Returns404Problem()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/boards/{Guid.CreateVersion7()}", CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task GetAll_WithOrderFilter_ReturnsOnlyBoardsUsedByThatOrderIncludingSharedOnes()
    {
        using var client = factory.CreateClient();
        var shared = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Shared", "C1");
        var onlyJanuary = await client.CreateBoardWithNewComponentAsync(CancellationToken, "OnlyJanuary", "C2");
        var onlyFebruary = await client.CreateBoardWithNewComponentAsync(CancellationToken, "OnlyFebruary", "C3");
        await client.CreateBoardWithNewComponentAsync(CancellationToken, "Unused", "C4");
        var january = await client.CreateOrderAsync([shared, onlyJanuary], CancellationToken, "January");
        var february = await client.CreateOrderAsync([shared, onlyFebruary], CancellationToken, "February");

        using var januaryResponse = await client.GetAsync($"/api/boards?orderId={january}", CancellationToken);
        using var februaryResponse = await client.GetAsync($"/api/boards?orderId={february}", CancellationToken);
        using var allResponse = await client.GetAsync("/api/boards", CancellationToken);

        CollectionAssert.AreEquivalent(new[] { "Shared", "OnlyJanuary" }, Descriptions(await januaryResponse.ReadJsonAsync(CancellationToken)));
        CollectionAssert.AreEquivalent(new[] { "Shared", "OnlyFebruary" }, Descriptions(await februaryResponse.ReadJsonAsync(CancellationToken)));
        Assert.AreEqual(4, (await allResponse.ReadJsonAsync(CancellationToken)).GetArrayLength());
    }

    [TestMethod]
    public async Task GetAll_FilterWithInvalidGuid_Returns400()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/boards?orderId=not-a-guid", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Put_ExistingBoard_ReplacesComponentsAndReleasesTheOldOnes()
    {
        using var client = factory.CreateClient();
        var kept = await client.CreateComponentAsync(CancellationToken, "Kept");
        var released = await client.CreateComponentAsync(CancellationToken, "Released");
        var added = await client.CreateComponentAsync(CancellationToken, "Added");
        var boardId = await client.CreateBoardAsync([kept, released], CancellationToken, "Old");

        using var response = await client.PutAsJsonAsync($"/api/boards/{boardId}", new { description = "New", length = 200m, width = 90.5m, componentIds = new[] { kept, added } }, CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var stored = await (await client.GetAsync($"/api/boards/{boardId}", CancellationToken)).ReadJsonAsync(CancellationToken);
        Assert.AreEqual("New", stored.GetProperty("description").GetString());
        Assert.AreEqual(200m, stored.GetProperty("length").GetDecimal());
        CollectionAssert.AreEquivalent(new[] { "Kept", "Added" }, Descriptions(stored.GetProperty("components")));
        Assert.AreEqual(HttpStatusCode.NoContent, await client.StatusOfAsync(HttpMethod.Delete, $"/api/components/{released}", CancellationToken));
    }

    [TestMethod]
    public async Task Put_NoComponents_Returns400AndKeepsTheBoardAsItWas()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Old");

        using var response = await client.PutAsJsonAsync($"/api/boards/{boardId}", new { description = "New", length = 1m, width = 1m, componentIds = Array.Empty<Guid>() }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        var stored = await (await client.GetAsync($"/api/boards/{boardId}", CancellationToken)).ReadJsonAsync(CancellationToken);
        Assert.AreEqual("Old", stored.GetProperty("description").GetString());
        Assert.AreEqual(1, stored.GetProperty("components").GetArrayLength());
    }

    [TestMethod]
    public async Task Put_UnknownComponent_Returns404AndKeepsTheBoardAsItWas()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken, "Old");

        using var response = await client.PutAsJsonAsync($"/api/boards/{boardId}", new { description = "New", length = 1m, width = 1m, componentIds = new[] { Guid.CreateVersion7() } }, CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
        var stored = await (await client.GetAsync($"/api/boards/{boardId}", CancellationToken)).ReadJsonAsync(CancellationToken);
        Assert.AreEqual("Old", stored.GetProperty("description").GetString());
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
    public async Task Delete_BoardUsedByOrders_Returns409ListingEveryOrderThatUsesIt()
    {
        using var client = factory.CreateClient();
        var boardId = await client.CreateBoardWithNewComponentAsync(CancellationToken);
        var january = await client.CreateOrderAsync([boardId], CancellationToken, "January batch");
        var february = await client.CreateOrderAsync([boardId], CancellationToken, "February batch");

        using var response = await client.DeleteAsync($"/api/boards/{boardId}", CancellationToken);

        response.AssertProblem(HttpStatusCode.Conflict);
        var json = await response.ReadJsonAsync(CancellationToken);
        Assert.Contains("cannot be deleted", json.GetProperty("title").GetString()!);
        var reasons = json.GetProperty("reasons").EnumerateArray().Select(reason => reason.GetString()!).ToList();
        Assert.HasCount(2, reasons);
        Assert.IsTrue(reasons.Any(reason => reason.Contains(january.ToString(), StringComparison.Ordinal) && reason.Contains("January batch", StringComparison.Ordinal)));
        Assert.IsTrue(reasons.Any(reason => reason.Contains(february.ToString(), StringComparison.Ordinal) && reason.Contains("February batch", StringComparison.Ordinal)));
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
