using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Common.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class QuantityAttribute() : RangeAttribute(DomainRules.MinimumQuantity, int.MaxValue);
