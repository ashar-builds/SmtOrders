using SmtOrders.Client.Common.Api;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Features.Orders;

public sealed class GetOrdersHandler(IOrdersApi api, ILogger<GetOrdersHandler> logger) : IHandler
{
    public async Task<Result<PagedResponse<OrderResponse>>> HandleAsync(ListRequest list, Guid? boardId, CancellationToken cancellationToken) =>
        (await api.GetOrdersAsync(list.Page, list.PageSize, list.Search, list.SortBy, list.Descending, boardId, cancellationToken)
            .ToResultAsync(logger)).Logged(logger, "Loading the orders");
}
