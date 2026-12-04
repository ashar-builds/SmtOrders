using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Common.Validation;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Orders;

namespace SmtOrders.Api.Features.Boards;

/// <summary>Payload for creating a board.</summary>
public sealed record CreateBoardRequest
{
    /// <summary>The identifier of the order the board is added to.</summary>
    public required Guid OrderId { get; init; }

    /// <summary>The description of the board.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The length of the board in millimetres.</summary>
    [Dimension]
    public required decimal Length { get; init; }

    /// <summary>The width of the board in millimetres.</summary>
    [Dimension]
    public required decimal Width { get; init; }
}

public sealed partial class CreateBoardHandler(
    IBoardRepository boards,
    IOrderRepository orders,
    ILogger<CreateBoardHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(CreateBoardRequest request, CancellationToken cancellationToken)
    {
        if (!await orders.ExistsAsync(request.OrderId, cancellationToken))
        {
            return OrderErrors.NotFound(request.OrderId);
        }

        var board = new Board
        {
            OrderId = request.OrderId,
            Description = request.Description,
            Length = request.Length,
            Width = request.Width,
        };

        boards.Add(board);
        await boards.SaveChangesAsync(cancellationToken);

        LogBoardCreated(board.Id, board.OrderId);
        return new IdResponse(board.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Board {BoardId} was created for order {OrderId}")]
    private partial void LogBoardCreated(Guid boardId, Guid orderId);
}
