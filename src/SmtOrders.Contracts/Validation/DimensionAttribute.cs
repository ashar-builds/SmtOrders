using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Contracts.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class DimensionAttribute : RangeAttribute
{
    public DimensionAttribute()
        : base(typeof(decimal), DomainRules.MinimumDimension, DomainRules.MaximumDimension)
    {
        ParseLimitsInInvariantCulture = true;
        ConvertValueInInvariantCulture = true;
    }
}
