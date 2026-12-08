using Refit;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Client.Features.Orders;

public interface IOrdersApi
{
    [Get("/api/orders")]
    Task<IApiResponse<PagedResponse<OrderResponse>>> GetOrdersAsync(
        int page, int pageSize, string? search, string? sortBy, bool? descending, Guid? boardId, CancellationToken cancellationToken);

    [Post("/api/orders")]
    Task<IApiResponse<IdResponse>> CreateOrderAsync([Body] CreateOrderRequest request, CancellationToken cancellationToken);

    [Put("/api/orders/{id}")]
    Task<IApiResponse<IdResponse>> UpdateOrderAsync(Guid id, [Body] UpdateOrderRequest request, CancellationToken cancellationToken);

    [Delete("/api/orders/{id}")]
    Task<IApiResponse> DeleteOrderAsync(Guid id, CancellationToken cancellationToken);
}
