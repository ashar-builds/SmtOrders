using System.Net.Http.Headers;
using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

namespace SmtOrders.Client.Common.Auth;

/// <summary>Sends the signed-in user's access token with each API call.</summary>
internal sealed partial class ApiTokenHandler(IAccessTokenProvider tokens, ILogger<ApiTokenHandler> logger) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var result = await tokens.RequestAccessToken();

        if (result.TryGetToken(out var token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);
        }
        else
        {
            LogNoToken(result.Status);
        }

        return await base.SendAsync(request, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "No access token is available ({Status}); the call is sent without one")]
    private partial void LogNoToken(AccessTokenResultStatus status);
}
