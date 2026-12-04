using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Orders;

/// <summary>Payload for updating an order.</summary>
public sealed record UpdateOrderRequest
{
    /// <summary>The new description of the order.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The new date and time at which the order was placed.</summary>
    public required DateTimeOffset OrderDate { get; init; }
}

public sealed partial class UpdateOrderHandler(IOrderRepository repository, ILogger<UpdateOrderHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(Guid id, UpdateOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await repository.FindAsync(id, cancellationToken);

        if (order is null)
        {
            return OrderErrors.NotFound(id);
        }

        order.Description = request.Description;
        order.OrderDate = request.OrderDate;
        await repository.SaveChangesAsync(cancellationToken);

        LogOrderUpdated(order.Id);
        return new IdResponse(order.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} was updated")]
    private partial void LogOrderUpdated(Guid orderId);
}
