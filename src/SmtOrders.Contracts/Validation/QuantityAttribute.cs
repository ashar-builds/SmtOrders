using System.ComponentModel.DataAnnotations;
using SmtOrders.Contracts.Common;

namespace SmtOrders.Contracts.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class QuantityAttribute() : RangeAttribute(DomainRules.MinimumQuantity, DomainRules.MaximumQuantity);
