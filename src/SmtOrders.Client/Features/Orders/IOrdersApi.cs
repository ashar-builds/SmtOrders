using Refit;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Client.Features.Orders;

public interface IOrdersApi
{
    [Get("/api/orders")]
    Task<IApiResponse<IReadOnlyList<OrderResponse>>> GetOrdersAsync(CancellationToken cancellationToken);

    [Post("/api/orders")]
    Task<IApiResponse<IdResponse>> CreateOrderAsync([Body] CreateOrderRequest request, CancellationToken cancellationToken);

    [Put("/api/orders/{id}")]
    Task<IApiResponse<IdResponse>> UpdateOrderAsync(Guid id, [Body] UpdateOrderRequest request, CancellationToken cancellationToken);

    [Delete("/api/orders/{id}")]
    Task<IApiResponse> DeleteOrderAsync(Guid id, CancellationToken cancellationToken);
}
