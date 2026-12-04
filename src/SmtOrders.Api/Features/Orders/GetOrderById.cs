using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Features.Orders;

public sealed class GetOrderByIdHandler(IOrderRepository repository) : IHandler
{
    public async Task<Result<OrderResponse>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        if (InputGuard.Id(id, nameof(id)) is { } invalid)
        {
            return invalid;
        }

        var order = await repository.GetWithBoardsAndComponentsAsync(id, cancellationToken);

        if (order is null)
        {
            return OrderErrors.NotFound(id);
        }

        return order.ToResponse();
    }
}
