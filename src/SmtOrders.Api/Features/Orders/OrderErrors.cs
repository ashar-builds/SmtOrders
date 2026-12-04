using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Features.Orders;

internal static class OrderErrors
{
    public static NotFoundError NotFound(Guid id) => new($"Order {id} was not found.");
}
