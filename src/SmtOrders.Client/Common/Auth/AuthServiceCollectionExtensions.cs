namespace SmtOrders.Client.Common.Auth;

public static class AuthServiceCollectionExtensions
{
    public static IServiceCollection AddClientAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(Auth0ClientOptions.SectionName);

        services.AddOptions<Auth0ClientOptions>()
            .Bind(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddOidcAuthentication(options =>
        {
            options.ProviderOptions.Authority = $"https://{section[nameof(Auth0ClientOptions.Domain)]}";
            options.ProviderOptions.ClientId = section[nameof(Auth0ClientOptions.ClientId)];
            options.ProviderOptions.ResponseType = "code";
            options.ProviderOptions.AdditionalProviderParameters.Add("audience", section[nameof(Auth0ClientOptions.Audience)] ?? string.Empty);
        });

        return services;
    }
}
