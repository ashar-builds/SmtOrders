using System.Security.Claims;
using Auth0.AspNetCore.Authentication.Api;
using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace SmtOrders.Api.Common.Api;

public static partial class AuthenticationServiceCollectionExtensions
{
    public const string AccessPolicy = "SmtOrdersAccess";

    /// <summary>Holds the Auth0 domain and API audience. Neither is a secret, and the API does not start without them.</summary>
    public const string ConfigurationSection = "Auth0";

    /// <summary>The permission an Auth0 user needs. Signing in alone is not enough.</summary>
    public const string Permission = "manage:orders";

    private const string PermissionClaim = "permissions";

    public static IServiceCollection AddApiAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuth0ApiAuthentication(configuration.GetSection(ConfigurationSection));

        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, LogFailures);

        services.AddAuthorizationBuilder()
            .AddPolicy(AccessPolicy, policy => policy.RequireAuthenticatedUser().RequireClaim(PermissionClaim, Permission));

        return services;
    }

    private static void LogFailures(JwtBearerOptions options)
    {
        options.Events ??= new JwtBearerEvents();
        var failed = options.Events.OnAuthenticationFailed;
        var forbidden = options.Events.OnForbidden;

        options.Events.OnAuthenticationFailed = context =>
        {
            var errorType = context.Exception.GetType().Name;
            LogTokenRejected(Logger(context.HttpContext), errorType);
            return failed(context);
        };

        options.Events.OnForbidden = context =>
        {
            var user = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            LogForbidden(Logger(context.HttpContext), user, Permission);
            return forbidden(context);
        };
    }

    private static ILogger Logger(HttpContext context) =>
        context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AuthenticationServiceCollectionExtensions).FullName!);

    [LoggerMessage(Level = LogLevel.Warning, Message = "An access token was rejected: {ErrorType}")]
    private static partial void LogTokenRejected(ILogger logger, string errorType);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User {User} was refused because the permission {Permission} is missing")]
    private static partial void LogForbidden(ILogger logger, string? user, string permission);
}
