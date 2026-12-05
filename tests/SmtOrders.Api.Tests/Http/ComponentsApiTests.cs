using System.Net;
using System.Net.Http.Json;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class ComponentsApiTests(TestContext testContext) : IDisposable
{
    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    [TestMethod]
    public async Task Post_ValidComponent_Returns201WithoutNeedingAnyBoard()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/components", new { description = "Resistor 10k", quantity = 25 }, CancellationToken);

        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<IdResponse>(CancellationToken);
        Assert.AreEqual(7, body!.Id.Version);
        Assert.AreEqual($"/api/components/{body.Id}", response.Headers.Location!.ToString());
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-3)]
    public async Task Post_QuantityBelowMinimum_Returns400NamingTheField(int quantity)
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/components", new { description = "Resistor", quantity }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
        var errors = (await response.ReadJsonAsync(CancellationToken)).GetProperty("errors");
        Assert.IsTrue(errors.TryGetProperty("Quantity", out _));
    }

    [TestMethod]
    public async Task Post_FractionalQuantity_Returns400()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostRawJsonAsync("/api/components", """{"description":"Resistor","quantity":1.5}""", CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Post_DescriptionLongerThanLimit_Returns400()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/components", new { description = new string('a', DomainRules.DescriptionMaxLength + 1), quantity = 1 }, CancellationToken);

        response.AssertProblem(HttpStatusCode.BadRequest);
    }

    [TestMethod]
    public async Task Get_ExistingComponent_ReturnsComponentWithoutAnyParentFields()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken, "Capacitor", 8);

        using var response = await client.GetAsync($"/api/components/{componentId}", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var json = await response.ReadJsonAsync(CancellationToken);
        Assert.AreEqual("Capacitor", json.GetProperty("description").GetString());
        Assert.AreEqual(8, json.GetProperty("quantity").GetInt32());
        Assert.IsFalse(json.TryGetProperty("boardId", out _));
    }

    [TestMethod]
    public async Task Get_UnknownComponent_Returns404Problem()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/components/{Guid.CreateVersion7()}", CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task GetAll_WithBoardFilter_ReturnsOnlyComponentsOfThatBoardAndSharedOnesForBoth()
    {
        using var client = factory.CreateClient();
        var shared = await client.CreateComponentAsync(CancellationToken, "Shared");
        var onlyFront = await client.CreateComponentAsync(CancellationToken, "OnlyFront");
        var onlyRear = await client.CreateComponentAsync(CancellationToken, "OnlyRear");
        await client.CreateComponentAsync(CancellationToken, "Unused");
        var front = await client.CreateBoardAsync([shared, onlyFront], CancellationToken, "Front");
        var rear = await client.CreateBoardAsync([shared, onlyRear], CancellationToken, "Rear");

        using var frontResponse = await client.GetAsync($"/api/components?boardId={front}", CancellationToken);
        using var rearResponse = await client.GetAsync($"/api/components?boardId={rear}", CancellationToken);
        using var allResponse = await client.GetAsync("/api/components", CancellationToken);

        CollectionAssert.AreEquivalent(new[] { "Shared", "OnlyFront" }, Descriptions(await frontResponse.ReadJsonAsync(CancellationToken)));
        CollectionAssert.AreEquivalent(new[] { "Shared", "OnlyRear" }, Descriptions(await rearResponse.ReadJsonAsync(CancellationToken)));
        Assert.AreEqual(4, (await allResponse.ReadJsonAsync(CancellationToken)).GetArrayLength());
    }

    [TestMethod]
    public async Task Put_ExistingComponent_Returns200AndPersistsTheChange()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken, "Old", 1);

        using var response = await client.PutAsJsonAsync($"/api/components/{componentId}", new { description = "New", quantity = 40 }, CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var stored = await (await client.GetAsync($"/api/components/{componentId}", CancellationToken)).ReadJsonAsync(CancellationToken);
        Assert.AreEqual("New", stored.GetProperty("description").GetString());
        Assert.AreEqual(40, stored.GetProperty("quantity").GetInt32());
    }

    [TestMethod]
    public async Task Put_ComponentUsedByABoard_StillUpdatesAndTheBoardSeesTheChange()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken, "Old", 1);
        var boardId = await client.CreateBoardAsync([componentId], CancellationToken);

        await client.PutAsJsonAsync($"/api/components/{componentId}", new { description = "New", quantity = 2 }, CancellationToken);

        var board = await (await client.GetAsync($"/api/boards/{boardId}", CancellationToken)).ReadJsonAsync(CancellationToken);
        Assert.AreEqual("New", board.GetProperty("components")[0].GetProperty("description").GetString());
    }

    [TestMethod]
    public async Task Put_UnknownComponent_Returns404Problem()
    {
        using var client = factory.CreateClient();

        using var response = await client.PutAsJsonAsync($"/api/components/{Guid.CreateVersion7()}", new { description = "New", quantity = 1 }, CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task Delete_UnusedComponent_Returns204ThenTheComponentIsGone()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken);

        using var response = await client.DeleteAsync($"/api/components/{componentId}", CancellationToken);

        Assert.AreEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.AreEqual(HttpStatusCode.NotFound, (await client.GetAsync($"/api/components/{componentId}", CancellationToken)).StatusCode);
    }

    [TestMethod]
    public async Task Delete_ComponentUsedByBoards_Returns409ListingEveryBoardThatUsesIt()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken, "Resistor");
        var front = await client.CreateBoardAsync([componentId], CancellationToken, "Front panel");
        var rear = await client.CreateBoardAsync([componentId], CancellationToken, "Rear panel");

        using var response = await client.DeleteAsync($"/api/components/{componentId}", CancellationToken);

        response.AssertProblem(HttpStatusCode.Conflict);
        var json = await response.ReadJsonAsync(CancellationToken);
        Assert.Contains("cannot be deleted", json.GetProperty("title").GetString()!);
        var reasons = json.GetProperty("reasons").EnumerateArray().Select(reason => reason.GetString()!).ToList();
        Assert.HasCount(2, reasons);
        Assert.IsTrue(reasons.Any(reason => reason.Contains(front.ToString(), StringComparison.Ordinal) && reason.Contains("Front panel", StringComparison.Ordinal)));
        Assert.IsTrue(reasons.Any(reason => reason.Contains(rear.ToString(), StringComparison.Ordinal) && reason.Contains("Rear panel", StringComparison.Ordinal)));
        Assert.AreEqual(HttpStatusCode.OK, (await client.GetAsync($"/api/components/{componentId}", CancellationToken)).StatusCode);
    }

    [TestMethod]
    public async Task Delete_UnknownComponent_Returns404Problem()
    {
        using var client = factory.CreateClient();

        using var response = await client.DeleteAsync($"/api/components/{Guid.CreateVersion7()}", CancellationToken);

        response.AssertProblem(HttpStatusCode.NotFound);
    }

    private static string[] Descriptions(System.Text.Json.JsonElement array) =>
        array.EnumerateArray().Select(item => item.GetProperty("description").GetString()!).ToArray();
}
