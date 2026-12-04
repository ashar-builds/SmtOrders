using System.ComponentModel.DataAnnotations;

namespace SmtOrders.Api.Tests.Support;

internal static class ValidationAssert
{
    public static IReadOnlyList<string> InvalidMembers(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, validateAllProperties: true);
        return results.SelectMany(result => result.MemberNames).ToList();
    }

    public static decimal Dec(string value) => decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
