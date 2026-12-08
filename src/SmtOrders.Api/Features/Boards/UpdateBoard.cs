using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Features.Components;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Boards;

public sealed partial class UpdateBoardHandler(
    IBoardRepository boards,
    IComponentRepository components,
    ILogger<UpdateBoardHandler> logger) : IHandler
{
    private const string Operation = "Updating a board";

    public async Task<Result<IdResponse>> HandleAsync(Guid id, UpdateBoardRequest request, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Combine(InputGuard.Id(id, nameof(id)), InputGuard.Request(request)) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var board = await boards.GetWithComponentsAsync(id, cancellationToken);

        if (board is null)
        {
            logger.NotFound(Operation, id);
            return BoardErrors.NotFound(id);
        }

        var selected = await components.GetByIdsAsync(request.ComponentIds.ToList(), cancellationToken);
        var missing = Selection.Missing(request.ComponentIds, selected);

        if (missing.Count > 0)
        {
            logger.MissingSelection(Operation, missing);
            return ComponentErrors.NotFound(missing);
        }

        board.Description = request.Description;
        board.Length = request.Length;
        board.Width = request.Width;
        board.ReplaceComponents(selected);
        logger.Saving(Operation);
        await boards.SaveChangesAsync(cancellationToken);

        LogBoardUpdated(board.Id, selected.Count);
        return new IdResponse(board.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Board {BoardId} was updated and now uses {ComponentCount} components")]
    private partial void LogBoardUpdated(Guid boardId, int componentCount);
}
