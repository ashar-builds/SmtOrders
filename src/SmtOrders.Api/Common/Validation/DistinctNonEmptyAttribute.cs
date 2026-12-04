using System.ComponentModel.DataAnnotations;

namespace SmtOrders.Api.Common.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class DistinctNonEmptyAttribute() : MinLengthAttribute(1)
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var memberNames = validationContext.MemberName is null ? null : new[] { validationContext.MemberName };

        if (value is not IReadOnlyCollection<Guid> ids || ids.Count == 0)
        {
            return new ValidationResult($"The field {validationContext.DisplayName} must contain at least one id.", memberNames);
        }

        if (ids.Contains(Guid.Empty))
        {
            return new ValidationResult($"The field {validationContext.DisplayName} must not contain the empty id.", memberNames);
        }

        return ids.Distinct().Count() == ids.Count
            ? ValidationResult.Success
            : new ValidationResult($"The field {validationContext.DisplayName} must not contain duplicate ids.", memberNames);
    }
}
