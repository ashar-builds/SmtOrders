using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Contracts.Validation;

/// <summary>A list of ids that may be empty, without duplicates or the empty id, and no longer than one request allows.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class DistinctIdsAttribute() : MaxLengthAttribute(DomainRules.MaximumSelectionChange)
{
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        var memberNames = validationContext.MemberName is null ? null : new[] { validationContext.MemberName };
        ValidationResult Invalid(string problem) => new($"The field {validationContext.DisplayName} {problem}.", memberNames);

        if (value is not IReadOnlyCollection<Guid> ids)
        {
            return Invalid("must be a list of ids");
        }

        if (ids.Count > DomainRules.MaximumSelectionChange)
        {
            return Invalid($"must contain at most {DomainRules.MaximumSelectionChange} ids");
        }

        if (ids.Contains(Guid.Empty))
        {
            return Invalid("must not contain the empty id");
        }

        return ids.Distinct().Count() == ids.Count ? ValidationResult.Success : Invalid("must not contain duplicate ids");
    }
}
