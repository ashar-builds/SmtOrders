using System.Net;
using System.Text.Json;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Tests.Contracts;

[TestClass]
[DoNotParallelize]
public sealed class ApiProblemTests(TestContext testContext) : IDisposable
{
    private static readonly JsonSerializerOptions Options = ApiJson.Configure(new JsonSerializerOptions());

    private readonly ApiFactory factory = new();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    public void Dispose() => factory.Dispose();

    [TestMethod]
    public void Deserialize_ProblemWithEveryExtension_ReadsEveryField()
    {
        const string body = "{\"title\":\"T\",\"status\":409,\"detail\":\"D\",\"errors\":{\"Name\":[\"a\",\"b\"]},\"reasons\":[\"r1\",\"r2\"]}";

        var problem = JsonSerializer.Deserialize<ApiProblem>(body, Options)!;

        Assert.AreEqual("T", problem.Title);
        Assert.AreEqual(409, problem.Status);
        Assert.AreEqual("D", problem.Detail);
        CollectionAssert.AreEqual(new[] { "a", "b" }, problem.Errors!["Name"]);
        CollectionAssert.AreEqual(new[] { "r1", "r2" }, problem.Reasons!.ToArray());
    }

    [TestMethod]
    public void Serialize_ThenDeserialize_RoundTrips()
    {
        var original = new ApiProblem("T", 400, null, new Dictionary<string, string[]> { ["Field"] = ["bad"] }, ["why"]);

        var copy = JsonSerializer.Deserialize<ApiProblem>(JsonSerializer.Serialize(original, Options), Options)!;

        Assert.AreEqual(original.Title, copy.Title);
        Assert.AreEqual(original.Status, copy.Status);
        CollectionAssert.AreEqual(original.Errors!["Field"], copy.Errors!["Field"]);
        CollectionAssert.AreEqual(original.Reasons!.ToArray(), copy.Reasons!.ToArray());
    }

    [TestMethod]
    public async Task ValidationFailure_FromTheRealApi_ReadsAsAnApiProblemWithFieldErrors()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/api/components", new { description = " ", quantity = 0 }, CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ApiProblem>(Options, CancellationToken);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.AreEqual(400, problem!.Status);
        Assert.IsTrue(problem.Errors!.ContainsKey("Description"));
        Assert.IsTrue(problem.Errors.ContainsKey("Quantity"));
    }

    [TestMethod]
    public async Task NotFound_FromTheRealApi_ReadsAsAnApiProblemWithATitle()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync($"/api/components/{Guid.CreateVersion7()}", CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ApiProblem>(Options, CancellationToken);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.AreEqual(404, problem!.Status);
        Assert.Contains("was not found", problem.Title!);
    }

    [TestMethod]
    public async Task Conflict_FromTheRealApi_ReadsAsAnApiProblemWithoutReasons()
    {
        using var client = factory.CreateClient();
        var componentId = await client.CreateComponentAsync(CancellationToken);
        await client.CreateBoardAsync([componentId], CancellationToken);

        using var response = await client.DeleteAsync($"/api/components/{componentId}", CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<ApiProblem>(Options, CancellationToken);

        Assert.AreEqual(HttpStatusCode.Conflict, response.StatusCode);
        Assert.AreEqual(409, problem!.Status);
        Assert.IsNull(problem.Reasons);
        Assert.IsNotNull(problem.Title);
    }
}
