using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Orders;

public sealed partial class DeleteOrderHandler(IOrderRepository repository, ILogger<DeleteOrderHandler> logger) : IHandler
{
    private const string Operation = "Deleting an order";

    public async Task<Result<Unit>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Id(id, nameof(id)) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var order = await repository.FindAsync(id, cancellationToken);

        if (order is null)
        {
            logger.NotFound(Operation, id);
            return OrderErrors.NotFound(id);
        }

        repository.Remove(order);
        logger.Saving(Operation);
        await repository.SaveChangesAsync(cancellationToken);

        LogOrderDeleted(id);
        return Unit.Value;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} was deleted and its boards were released")]
    private partial void LogOrderDeleted(Guid orderId);
}
