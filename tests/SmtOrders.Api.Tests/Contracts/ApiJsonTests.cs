using System.Text.Json;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;

namespace SmtOrders.Api.Tests.Contracts;

[TestClass]
public sealed class ApiJsonTests
{
    private static readonly JsonSerializerOptions Options = ApiJson.Configure(new JsonSerializerOptions());

    [TestMethod]
    public void Configure_ReturnsTheSameOptionsForChaining()
    {
        var options = new JsonSerializerOptions();

        Assert.AreSame(options, ApiJson.Configure(options));
    }

    [TestMethod]
    public void Configure_NullOptions_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => ApiJson.Configure(null!));

    [TestMethod]
    public void Serialize_UsesCamelCaseNames()
    {
        var json = JsonSerializer.Serialize(new ComponentResponse(Guid.Empty, "Resistor", 5), Options);

        Assert.AreEqual("{\"id\":\"00000000-0000-0000-0000-000000000000\",\"description\":\"Resistor\",\"quantity\":5}", json);
    }

    [TestMethod]
    public void Serialize_LeavesNullsOut()
    {
        var json = JsonSerializer.Serialize(new ApiProblem("Title", null, null, null, null), Options);

        Assert.AreEqual("{\"title\":\"Title\"}", json);
    }

    [TestMethod]
    public void Deserialize_NumberSentAsString_IsRejected() =>
        Assert.ThrowsExactly<JsonException>(() =>
            JsonSerializer.Deserialize<CreateComponentRequest>("{\"description\":\"x\",\"quantity\":\"5\"}", Options));

    [TestMethod]
    public void Deserialize_WrongCasing_IsRejected() =>
        Assert.ThrowsExactly<JsonException>(() =>
            JsonSerializer.Deserialize<CreateComponentRequest>("{\"Description\":\"x\",\"Quantity\":5}", Options));

    [TestMethod]
    public void Deserialize_DuplicateProperty_IsRejected() =>
        Assert.ThrowsExactly<JsonException>(() =>
            JsonSerializer.Deserialize<CreateComponentRequest>("{\"description\":\"x\",\"description\":\"y\",\"quantity\":5}", Options));

    [TestMethod]
    public void Deserialize_ValidPayload_ReadsEveryField()
    {
        var request = JsonSerializer.Deserialize<CreateComponentRequest>("{\"description\":\"x\",\"quantity\":5}", Options);

        Assert.AreEqual("x", request!.Description);
        Assert.AreEqual(5, request.Quantity);
    }
}
