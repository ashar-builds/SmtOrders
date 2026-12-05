using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using SmtOrders.Api.Common.Options;

namespace SmtOrders.Api.Common.Api;

internal sealed class ClientCorsPolicySetup(IOptions<AllowedOriginsOptions> origins) : IConfigureOptions<CorsOptions>
{
    public void Configure(CorsOptions options) =>
        options.AddPolicy(CorsServiceCollectionExtensions.PolicyName, policy => policy
            .WithOrigins(origins.Value.AllowedOrigins)
            .WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Put, HttpMethods.Delete)
            .WithHeaders(HeaderNames.ContentType)
            .WithExposedHeaders(HeaderNames.Location));
}
