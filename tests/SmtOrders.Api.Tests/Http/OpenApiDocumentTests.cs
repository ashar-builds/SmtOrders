using System.Net;
using System.Text.Json;
using SmtOrders.Api.Tests.Support;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Tests.Http;

[TestClass]
[DoNotParallelize]
public sealed class OpenApiDocumentTests(TestContext testContext)
{
    private static readonly string[] CollectionOperations = ["get", "post"];

    private static readonly string[] ItemOperations = ["get", "put", "delete"];

    private static readonly string[] ProblemJsonOnly = ["application/problem+json"];

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    [DataRow("/api/orders")]
    [DataRow("/api/boards")]
    [DataRow("/api/components")]
    public async Task Document_CollectionPath_DeclaresGetAndPost(string path)
    {
        var paths = await LoadPathsAsync();

        CollectionAssert.AreEquivalent(CollectionOperations, paths.GetProperty(path).EnumerateObject().Select(operation => operation.Name).ToArray());
    }

    [TestMethod]
    [DataRow("/api/orders/{id}")]
    [DataRow("/api/boards/{id}")]
    [DataRow("/api/components/{id}")]
    public async Task Document_ItemPath_DeclaresGetPutAndDelete(string path)
    {
        var paths = await LoadPathsAsync();

        CollectionAssert.AreEquivalent(ItemOperations, paths.GetProperty(path).EnumerateObject().Select(operation => operation.Name).ToArray());
    }

    [TestMethod]
    public async Task Document_EveryOperation_HasSummaryFromXmlDocumentation()
    {
        var paths = await LoadPathsAsync();

        foreach (var operation in AllOperations(paths))
        {
            Assert.IsTrue(operation.Value.TryGetProperty("summary", out var summary), $"{operation.Key} has no summary");
            Assert.IsFalse(string.IsNullOrWhiteSpace(summary.GetString()), $"{operation.Key} has an empty summary");
        }
    }

    [TestMethod]
    public async Task Document_ErrorResponses_AreProblemJson()
    {
        var paths = await LoadPathsAsync();

        foreach (var operation in AllOperations(paths))
        {
            foreach (var response in operation.Value.GetProperty("responses").EnumerateObject().Where(response => int.Parse(response.Name, System.Globalization.CultureInfo.InvariantCulture) >= 400))
            {
                var contentTypes = response.Value.GetProperty("content").EnumerateObject().Select(content => content.Name).ToArray();
                CollectionAssert.AreEqual(ProblemJsonOnly, contentTypes, $"{operation.Key} {response.Name}");
            }
        }
    }

    [TestMethod]
    public async Task Document_EveryOperationWithInputs_DeclaresBadRequest()
    {
        var paths = await LoadPathsAsync();

        foreach (var operation in AllOperations(paths))
        {
            var hasInputs = operation.Value.TryGetProperty("parameters", out _) || operation.Value.TryGetProperty("requestBody", out _);
            var declaresBadRequest = operation.Value.GetProperty("responses").TryGetProperty("400", out _);

            Assert.AreEqual(hasInputs, declaresBadRequest, $"{operation.Key}: inputs={hasInputs}, declares 400={declaresBadRequest}");
        }
    }

    [TestMethod]
    [DataRow("/api/orders/{id}", false)]
    [DataRow("/api/boards/{id}", true)]
    [DataRow("/api/components/{id}", true)]
    public async Task Document_Delete_DeclaresConflictOnlyForPartsThatCanBeInUse(string path, bool expectsConflict)
    {
        var paths = await LoadPathsAsync();

        var responses = paths.GetProperty(path).GetProperty("delete").GetProperty("responses");

        Assert.AreEqual(expectsConflict, responses.TryGetProperty("409", out _));
        Assert.IsTrue(responses.TryGetProperty("204", out var noContent));
        Assert.IsFalse(noContent.TryGetProperty("content", out _));
    }

    [TestMethod]
    public async Task Document_Post_DeclaresCreatedWithIdResponse()
    {
        var paths = await LoadPathsAsync();

        foreach (var path in new[] { "/api/orders", "/api/boards", "/api/components" })
        {
            var created = paths.GetProperty(path).GetProperty("post").GetProperty("responses").GetProperty("201");
            var schema = created.GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString();
            Assert.EndsWith("/IdResponse", schema!);
        }
    }

    [TestMethod]
    public async Task Document_BoardRequest_DescribesStrictNumbersAndLimits()
    {
        var schemas = await LoadSchemasAsync();

        var length = schemas.GetProperty("CreateBoardRequest").GetProperty("properties").GetProperty("length");
        Assert.AreEqual("number", length.GetProperty("type").GetString());
        Assert.AreEqual(0.001m, length.GetProperty("minimum").GetDecimal());

        var description = schemas.GetProperty("CreateBoardRequest").GetProperty("properties").GetProperty("description");
        Assert.AreEqual(DomainRules.DescriptionMaxLength, description.GetProperty("maxLength").GetInt32());
    }

    [TestMethod]
    public async Task Document_ComponentRequest_DescribesTheQuantityRangeAndAsksForNoBoard()
    {
        var schemas = await LoadSchemasAsync();

        var properties = schemas.GetProperty("CreateComponentRequest").GetProperty("properties");

        Assert.AreEqual(DomainRules.MinimumQuantity, properties.GetProperty("quantity").GetProperty("minimum").GetInt32());
        Assert.AreEqual(DomainRules.MaximumQuantity, properties.GetProperty("quantity").GetProperty("maximum").GetInt32());
        CollectionAssert.AreEquivalent(new[] { "description", "quantity" }, properties.EnumerateObject().Select(property => property.Name).ToArray());
    }

    [TestMethod]
    [DataRow("CreateBoardRequest", "componentIds")]
    [DataRow("CreateOrderRequest", "boardIds")]
    public async Task Document_SelectionRequests_DescribeARequiredNonEmptyListOfIds(string schemaName, string property)
    {
        var schemas = await LoadSchemasAsync();

        var schema = schemas.GetProperty(schemaName);
        var ids = schema.GetProperty("properties").GetProperty(property);

        Assert.IsTrue(schema.GetProperty("required").EnumerateArray().Any(required => required.GetString() == property));
        Assert.AreEqual("array", ids.GetProperty("type").GetString());
        Assert.AreEqual("uuid", ids.GetProperty("items").GetProperty("format").GetString());
        Assert.AreEqual(1, ids.GetProperty("minItems").GetInt32());
        Assert.AreEqual(DomainRules.MaximumSelectionChange, ids.GetProperty("maxItems").GetInt32());
    }

    [TestMethod]
    [DataRow("UpdateBoardRequest", "addComponentIds")]
    [DataRow("UpdateBoardRequest", "removeComponentIds")]
    [DataRow("UpdateOrderRequest", "addBoardIds")]
    [DataRow("UpdateOrderRequest", "removeBoardIds")]
    public async Task Document_UpdateRequests_DescribeOptionalCappedListsOfIds(string schemaName, string property)
    {
        var schemas = await LoadSchemasAsync();

        var schema = schemas.GetProperty(schemaName);

        Assert.IsFalse(schema.GetProperty("required").EnumerateArray().Any(required => required.GetString() == property));
        Assert.AreEqual(DomainRules.MaximumSelectionChange, schema.GetProperty("properties").GetProperty(property).GetProperty("maxItems").GetInt32());
    }

    [TestMethod]
    [DataRow("/api/orders", true)]
    [DataRow("/api/boards", true)]
    [DataRow("/api/components", false)]
    public async Task Document_Post_DeclaresNotFoundOnlyWhereAnExistingPartIsSelected(string path, bool expectsNotFound)
    {
        var paths = await LoadPathsAsync();

        var responses = paths.GetProperty(path).GetProperty("post").GetProperty("responses");

        Assert.AreEqual(expectsNotFound, responses.TryGetProperty("404", out _));
    }

    [TestMethod]
    public async Task Document_ResponseSchemas_HaveNoParentIdFields()
    {
        var schemas = await LoadSchemasAsync();

        Assert.IsFalse(schemas.GetProperty("BoardResponse").GetProperty("properties").TryGetProperty("orderId", out _));
        Assert.IsFalse(schemas.GetProperty("ComponentResponse").GetProperty("properties").TryGetProperty("boardId", out _));
    }

    [TestMethod]
    public async Task Scalar_ReferencePage_IsServed()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/scalar", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    private static IEnumerable<KeyValuePair<string, JsonElement>> AllOperations(JsonElement paths) =>
        paths.EnumerateObject().SelectMany(path => path.Value.EnumerateObject()
            .Select(operation => new KeyValuePair<string, JsonElement>($"{operation.Name.ToUpperInvariant()} {path.Name}", operation.Value)));

    private async Task<JsonElement> LoadPathsAsync() => (await LoadDocumentAsync()).GetProperty("paths");

    private async Task<JsonElement> LoadSchemasAsync() => (await LoadDocumentAsync()).GetProperty("components").GetProperty("schemas");

    private async Task<JsonElement> LoadDocumentAsync()
    {
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/openapi/v1.json", CancellationToken);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return await response.ReadJsonAsync(CancellationToken);
    }
}
