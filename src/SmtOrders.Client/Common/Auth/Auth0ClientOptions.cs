using System.ComponentModel.DataAnnotations;

namespace SmtOrders.Client.Common.Auth;

/// <summary>The Auth0 application the browser signs in with. These values are public by design.</summary>
public sealed class Auth0ClientOptions
{
    public const string SectionName = "Auth0";

    [Required(ErrorMessage = "Auth0:Domain is missing from the client's appsettings.json.")]
    [RegularExpression(@"^[A-Za-z0-9.-]+$", ErrorMessage = "Auth0:Domain is a host name only, without https:// or a path.")]
    public string Domain { get; set; } = string.Empty;

    [Required(ErrorMessage = "Auth0:ClientId is missing from the client's appsettings.json.")]
    public string ClientId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Auth0:Audience is missing from the client's appsettings.json.")]
    public string Audience { get; set; } = string.Empty;
}
