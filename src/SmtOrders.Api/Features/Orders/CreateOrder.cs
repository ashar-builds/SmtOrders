using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Orders;

/// <summary>Payload for creating an order.</summary>
public sealed record CreateOrderRequest
{
    /// <summary>The description of the order.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The date and time at which the order was placed.</summary>
    public required DateTimeOffset OrderDate { get; init; }
}

public sealed partial class CreateOrderHandler(IOrderRepository repository, ILogger<CreateOrderHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var order = new Order { Description = request.Description, OrderDate = request.OrderDate };

        repository.Add(order);
        await repository.SaveChangesAsync(cancellationToken);

        LogOrderCreated(order.Id);
        return new IdResponse(order.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} was created")]
    private partial void LogOrderCreated(Guid orderId);
}
