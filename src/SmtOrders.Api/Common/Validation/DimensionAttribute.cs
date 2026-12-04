using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Common.Validation;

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
