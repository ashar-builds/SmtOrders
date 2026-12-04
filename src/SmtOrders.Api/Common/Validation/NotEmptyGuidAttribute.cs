using System.ComponentModel.DataAnnotations;

namespace SmtOrders.Api.Common.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NotEmptyGuidAttribute()
    : ValidationAttribute("The field {0} must not be the empty id (00000000-0000-0000-0000-000000000000).")
{
    public override bool IsValid(object? value) => value is not Guid id || id != Guid.Empty;
}
