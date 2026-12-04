using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Common.Validation;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;

namespace SmtOrders.Api.Features.Orders;

/// <summary>Payload for creating an order from existing boards.</summary>
public sealed record CreateOrderRequest
{
    /// <summary>The description of the order.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The date and time at which the order was placed.</summary>
    public required DateTimeOffset OrderDate { get; init; }

    /// <summary>The identifiers of the existing boards the order includes. At least one, without duplicates.</summary>
    [DistinctNonEmpty]
    public required IReadOnlyList<Guid> BoardIds { get; init; }
}

public sealed partial class CreateOrderHandler(
    IOrderRepository orders,
    IBoardRepository boards,
    ILogger<CreateOrderHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        if (InputGuard.Request(request) is { } invalid)
        {
            return invalid;
        }

        var selected = await boards.GetByIdsAsync(request.BoardIds.ToList(), cancellationToken);
        var missing = Selection.Missing(request.BoardIds, selected);

        if (missing.Count > 0)
        {
            return BoardErrors.NotFound(missing);
        }

        var order = new Order { Description = request.Description, OrderDate = request.OrderDate };
        order.ReplaceBoards(selected);

        orders.Add(order);
        await orders.SaveChangesAsync(cancellationToken);

        LogOrderCreated(order.Id, selected.Count);
        return new IdResponse(order.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} was created with {BoardCount} boards")]
    private partial void LogOrderCreated(Guid orderId, int boardCount);
}
