using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Common.Validation;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;

namespace SmtOrders.Api.Features.Orders;

/// <summary>Payload for updating an order. The board selection is replaced as a whole.</summary>
public sealed record UpdateOrderRequest
{
    /// <summary>The new description of the order.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The new date and time at which the order was placed.</summary>
    public required DateTimeOffset OrderDate { get; init; }

    /// <summary>The identifiers of the boards the order includes from now on. Boards left out are released.</summary>
    [DistinctNonEmpty]
    public required IReadOnlyList<Guid> BoardIds { get; init; }
}

public sealed partial class UpdateOrderHandler(
    IOrderRepository orders,
    IBoardRepository boards,
    ILogger<UpdateOrderHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(Guid id, UpdateOrderRequest request, CancellationToken cancellationToken)
    {
        if (InputGuard.Combine(InputGuard.Id(id, nameof(id)), InputGuard.Request(request)) is { } invalid)
        {
            return invalid;
        }

        var order = await orders.GetWithBoardsAsync(id, cancellationToken);

        if (order is null)
        {
            return OrderErrors.NotFound(id);
        }

        var selected = await boards.GetByIdsAsync(request.BoardIds.ToList(), cancellationToken);
        var missing = Selection.Missing(request.BoardIds, selected);

        if (missing.Count > 0)
        {
            return BoardErrors.NotFound(missing);
        }

        order.Description = request.Description;
        order.OrderDate = request.OrderDate;
        order.ReplaceBoards(selected);
        await orders.SaveChangesAsync(cancellationToken);

        LogOrderUpdated(order.Id, selected.Count);
        return new IdResponse(order.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Order {OrderId} was updated and now includes {BoardCount} boards")]
    private partial void LogOrderUpdated(Guid orderId, int boardCount);
}
