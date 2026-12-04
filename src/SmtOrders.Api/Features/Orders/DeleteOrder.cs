using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Features.Orders;

public sealed partial class DeleteOrderHandler(IOrderRepository repository, ILogger<DeleteOrderHandler> logger) : IHandler
{
    public async Task<Result<Unit>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        if (InputGuard.Id(id, nameof(id)) is { } invalid)
        {
            return invalid;
        }

        var order = await repository.FindAsync(id, cancellationToken);

        if (order is null)
        {
            return OrderErrors.NotFound(id);
        }

        repository.Remove(order);
        await repository.SaveChangesAsync(cancellationToken);

        LogOrderDeleted(id);
        return Unit.Value;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} was deleted and its boards were released")]
    private partial void LogOrderDeleted(Guid orderId);
}
