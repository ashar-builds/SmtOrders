using System.Net;
using System.Text;

namespace SmtOrders.Client.Tests.Support;

internal sealed record RecordedRequest(HttpMethod Method, string PathAndQuery, string? Body, string Origin, string? RequestId, string? Authorization);

internal sealed class FakeApiServer : HttpMessageHandler
{
    private readonly List<(HttpMethod Method, string Path, Func<CancellationToken, Task<HttpResponseMessage>> Respond)> routes = [];

    private readonly List<RecordedRequest> requests = [];

    public IReadOnlyList<RecordedRequest> Requests
    {
        get
        {
            lock (requests)
            {
                return requests.ToList();
            }
        }
    }

    public FakeApiServer Respond(HttpMethod method, string path, HttpStatusCode status, string? json = null, string mediaType = "application/json")
    {
        routes.Insert(0, (method, path, _ => Task.FromResult(Build(status, json, mediaType))));
        return this;
    }

    public FakeApiServer Fail(HttpMethod method, string path, Exception exception)
    {
        routes.Insert(0, (method, path, _ => throw exception));
        return this;
    }

    public TaskCompletionSource Hold(HttpMethod method, string path, HttpStatusCode status, string? json = null)
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        routes.Insert(0, (method, path, async cancellationToken =>
        {
            await gate.Task.WaitAsync(cancellationToken);
            return Build(status, json, "application/json");
        }));
        return gate;
    }

    public FakeApiServer Problem(HttpMethod method, string path, HttpStatusCode status, string title, string? extensions = null)
    {
        var body = $"{{\"title\":\"{title}\",\"status\":{(int)status}{(extensions is null ? string.Empty : "," + extensions)}}}";
        return Respond(method, path, status, body, "application/problem+json");
    }

    public IReadOnlyList<RecordedRequest> RequestsTo(HttpMethod method, string path) =>
        Requests.Where(request => request.Method == method && Matches(path, request.PathAndQuery)).ToList();

    private static bool Matches(string expected, string pathAndQuery) =>
        expected.Contains('?', StringComparison.Ordinal) ? expected == pathAndQuery : expected == pathAndQuery.Split('?')[0];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
        var pathAndQuery = request.RequestUri!.PathAndQuery;

        lock (requests)
        {
            var requestId = request.Headers.TryGetValues("X-Request-ID", out var values) ? values.Single() : null;
            requests.Add(new RecordedRequest(request.Method, pathAndQuery, body, request.RequestUri.GetLeftPart(UriPartial.Authority), requestId, request.Headers.Authorization?.ToString()));
        }

        var route = routes.FirstOrDefault(candidate => candidate.Method == request.Method && Matches(candidate.Path, pathAndQuery));

        var response = route.Respond is null
            ? Build(HttpStatusCode.NotImplemented, $"No fake route for {request.Method} {pathAndQuery}", "text/plain")
            : await route.Respond(cancellationToken);

        response.RequestMessage = request;
        return response;
    }

    private static HttpResponseMessage Build(HttpStatusCode status, string? body, string mediaType)
    {
        var response = new HttpResponseMessage(status);

        if (body is not null)
        {
            response.Content = new StringContent(body, Encoding.UTF8, mediaType);
        }

        return response;
    }
}
