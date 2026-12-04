using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Common.Handlers;

internal static class InputGuard
{
    private const string Title = "The input is invalid.";

    public static ValidationError? Id(Guid id, string name) =>
        id == Guid.Empty ? Invalid($"The field {name} must not be the empty id.") : null;

    public static ValidationError? OptionalId(Guid? id, string name) =>
        id is null ? null : Id(id.Value, name);

    public static ValidationError? Request(object? request)
    {
        if (request is null)
        {
            return Invalid("The request is required.");
        }

        var results = new List<ValidationResult>();

        if (Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true))
        {
            return null;
        }

        return new ValidationError(Title, results.Select(result => result.ErrorMessage ?? "The request is invalid.").ToList());
    }

    public static ValidationError? Combine(params ValidationError?[] errors)
    {
        var reasons = errors.OfType<ValidationError>().SelectMany(error => error.Reasons).ToList();
        return reasons.Count == 0 ? null : new ValidationError(Title, reasons);
    }

    private static ValidationError Invalid(string reason) => new(Title, [reason]);
}
