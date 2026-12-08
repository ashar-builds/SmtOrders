using Microsoft.AspNetCore.Components.WebAssembly.Authentication;

namespace SmtOrders.Client.Tests.Support;

internal sealed class FakeTokenProvider : IAccessTokenProvider
{
    public const string Token = "test-access-token";

    public ValueTask<AccessTokenResult> RequestAccessToken() =>
        ValueTask.FromResult(new AccessTokenResult(
            AccessTokenResultStatus.Success,
            new AccessToken { Value = Token, Expires = DateTimeOffset.MaxValue },
            null,
            null));

    public ValueTask<AccessTokenResult> RequestAccessToken(AccessTokenRequestOptions options) => RequestAccessToken();
}
