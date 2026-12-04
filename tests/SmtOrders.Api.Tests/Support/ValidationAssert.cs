using System.ComponentModel.DataAnnotations;

namespace SmtOrders.Api.Tests.Support;

internal static class ValidationAssert
{
    public static IReadOnlyList<string> InvalidMembers(object instance) =>
        Run(instance).SelectMany(result => result.MemberNames).ToList();

    public static IReadOnlyList<string> Messages(object instance) =>
        Run(instance).Select(result => result.ErrorMessage ?? string.Empty).ToList();

    public static decimal Dec(string value) => decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    private static List<ValidationResult> Run(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results;
    }
}
