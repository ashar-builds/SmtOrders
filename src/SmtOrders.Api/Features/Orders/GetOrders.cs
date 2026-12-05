using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Orders;

public sealed class GetOrdersHandler(IOrderRepository repository) : IHandler
{
    public async Task<Result<IReadOnlyList<OrderResponse>>> HandleAsync(CancellationToken cancellationToken)
    {
        var orders = await repository.GetAllWithBoardsAndComponentsAsync(cancellationToken);

        IReadOnlyList<OrderResponse> responses = orders.Select(order => order.ToResponse()).ToList();
        return responses;
    }
}
