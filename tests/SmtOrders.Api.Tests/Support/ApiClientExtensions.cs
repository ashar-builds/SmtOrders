using System.Net;
using System.Text;
using System.Text.Json;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Api.Tests.Support;

internal static class ApiClientExtensions
{
    public static readonly DateTimeOffset SampleDate = new(2026, 12, 4, 8, 0, 0, TimeSpan.Zero);

    public static async Task<Guid> CreateComponentAsync(this HttpClient client, CancellationToken cancellationToken, string description = "Component", int quantity = 10)
    {
        var response = await client.PostAsJsonAsync("/api/components", new { description, quantity }, cancellationToken);
        return await ReadIdAsync(response, cancellationToken);
    }

    public static async Task<Guid> CreateBoardAsync(this HttpClient client, IEnumerable<Guid> componentIds, CancellationToken cancellationToken, string description = "Board")
    {
        var response = await client.PostAsJsonAsync("/api/boards", new { description, length = 100.5m, width = 50.25m, componentIds }, cancellationToken);
        return await ReadIdAsync(response, cancellationToken);
    }

    public static async Task<Guid> CreateOrderAsync(this HttpClient client, IEnumerable<Guid> boardIds, CancellationToken cancellationToken, string description = "Order")
    {
        var response = await client.PostAsJsonAsync("/api/orders", new { description, orderDate = SampleDate, boardIds }, cancellationToken);
        return await ReadIdAsync(response, cancellationToken);
    }

    public static async Task<Guid> CreateBoardWithNewComponentAsync(this HttpClient client, CancellationToken cancellationToken, string boardDescription = "Board", string componentDescription = "Component")
    {
        var componentId = await client.CreateComponentAsync(cancellationToken, componentDescription);
        return await client.CreateBoardAsync([componentId], cancellationToken, boardDescription);
    }

    public static Task<HttpResponseMessage> PostRawJsonAsync(this HttpClient client, string url, string json, CancellationToken cancellationToken) =>
        client.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"), cancellationToken);

    public static Task<JsonElement> ReadJsonAsync(this HttpResponseMessage response, CancellationToken cancellationToken) =>
        response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);

    public static void AssertProblem(this HttpResponseMessage response, HttpStatusCode expectedStatus)
    {
        Assert.AreEqual(expectedStatus, response.StatusCode);
        Assert.AreEqual("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    public static async Task<HttpStatusCode> StatusOfAsync(this HttpClient client, HttpMethod method, string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, url);
        using var response = await client.SendAsync(request, cancellationToken);
        return response.StatusCode;
    }

    public static async Task<JsonElement> ItemsAsync(this HttpClient client, string url, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync(url, cancellationToken);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        return (await response.ReadJsonAsync(cancellationToken)).GetProperty("items");
    }

    public static async Task<string[]> DescriptionsAsync(this HttpClient client, string url, CancellationToken cancellationToken) =>
        (await client.ItemsAsync(url, cancellationToken)).EnumerateArray().Select(item => item.GetProperty("description").GetString()!).ToArray();

    public static Task<JsonElement> GetElementAsync(this HttpClient client, string url, CancellationToken cancellationToken) =>
        client.GetFromJsonAsync<JsonElement>(url, cancellationToken);

    private static async Task<Guid> ReadIdAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        Assert.AreEqual(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<IdResponse>(cancellationToken);
        return body!.Id;
    }
}
