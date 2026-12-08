using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Orders;

public sealed partial class GetOrderByIdHandler(IOrderRepository repository, ILogger<GetOrderByIdHandler> logger) : IHandler
{
    private const string Operation = "Reading an order";

    public async Task<Result<OrderResponse>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Id(id, nameof(id)) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var order = await repository.GetWithBoardsAndComponentsAsync(id, cancellationToken);

        if (order is null)
        {
            logger.NotFound(Operation, id);
            return OrderErrors.NotFound(id);
        }

        LogOrderReturned(id);
        return order.ToResponse();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} was returned")]
    private partial void LogOrderReturned(Guid orderId);
}
