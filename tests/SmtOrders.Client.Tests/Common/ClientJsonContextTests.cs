using System.Text.Json;
using SmtOrders.Client.Common.Api;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Client.Tests.Common;

[TestClass]
public sealed class ClientJsonContextTests
{
    private static readonly Guid Id = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090cea07");

    private static readonly DateTimeOffset Date = new(2026, 12, 4, 8, 0, 0, TimeSpan.Zero);

    private static readonly JsonSerializerOptions Reflection = ApiJson.Configure(new JsonSerializerOptions());

    private static readonly ComponentResponse Component = new(Id, "Resistor", 5);

    private static readonly BoardResponse Board = new(Id, "Main", 120.5m, 80m, 1);

    public static IEnumerable<object[]> Samples =>
    [
        [new IdResponse(Id)],
        [new ApiProblem("Title", 409, "Detail", new Dictionary<string, string[]> { ["Field"] = ["bad"] }, ["why"])],
        [new CreateComponentRequest { Description = "Resistor", Quantity = 5 }],
        [new UpdateComponentRequest { Description = "Resistor", Quantity = 5 }],
        [Component],
        [new CreateBoardRequest { Description = "Main", Length = 120.5m, Width = 80m, ComponentIds = [Id] }],
        [new UpdateBoardRequest { Description = "Main", Length = 120.5m, Width = 80m, AddComponentIds = [Id] }],
        [Board],
        [new CreateOrderRequest { Description = "Batch", OrderDate = Date, BoardIds = [Id] }],
        [new UpdateOrderRequest { Description = "Batch", OrderDate = Date, AddBoardIds = [Id] }],
        [new OrderResponse(Id, "Batch", Date, 1)],
    ];

    [TestMethod]
    [DynamicData(nameof(Samples))]
    public void Serialize_WithTheGeneratedContext_MatchesTheReflectionBasedApiSettings(object sample)
    {
        var generated = JsonSerializer.Serialize(sample, sample.GetType(), ApiClientServiceCollectionExtensions.CreateJsonOptions());
        var reference = JsonSerializer.Serialize(sample, sample.GetType(), Reflection);

        Assert.AreEqual(reference, generated);
    }

    [TestMethod]
    [DynamicData(nameof(Samples))]
    public void Deserialize_WithTheGeneratedContext_RoundTripsEveryField(object sample)
    {
        var options = ApiClientServiceCollectionExtensions.CreateJsonOptions();
        var json = JsonSerializer.Serialize(sample, sample.GetType(), options);

        var copy = JsonSerializer.Deserialize(json, sample.GetType(), options)!;

        Assert.AreEqual(json, JsonSerializer.Serialize(copy, sample.GetType(), options));
    }

    [TestMethod]
    public void Lists_AreCoveredByTheContext()
    {
        var options = ApiClientServiceCollectionExtensions.CreateJsonOptions();

        Assert.AreEqual("{\"items\":[],\"totalCount\":0,\"page\":1,\"pageSize\":5}", JsonSerializer.Serialize(new PagedResponse<ComponentResponse>([], 0, 1, 5), options));
        Assert.AreEqual("{\"items\":[],\"totalCount\":0,\"page\":1,\"pageSize\":5}", JsonSerializer.Serialize(new PagedResponse<BoardResponse>([], 0, 1, 5), options));
        Assert.AreEqual("{\"items\":[],\"totalCount\":0,\"page\":1,\"pageSize\":5}", JsonSerializer.Serialize(new PagedResponse<OrderResponse>([], 0, 1, 5), options));
    }

    [TestMethod]
    public void Options_KeepTheStrictRulesOfTheApi()
    {
        var options = ApiClientServiceCollectionExtensions.CreateJsonOptions();

        Assert.ThrowsExactly<JsonException>(() => JsonSerializer.Deserialize<CreateComponentRequest>("{\"description\":\"x\",\"quantity\":\"5\"}", options));
        Assert.ThrowsExactly<JsonException>(() => JsonSerializer.Deserialize<CreateComponentRequest>("{\"Description\":\"x\",\"Quantity\":5}", options));
        Assert.ThrowsExactly<JsonException>(() => JsonSerializer.Deserialize<CreateComponentRequest>("{\"description\":\"x\",\"description\":\"y\",\"quantity\":5}", options));
    }
}
