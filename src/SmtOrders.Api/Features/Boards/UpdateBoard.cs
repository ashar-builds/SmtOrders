using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Features.Components;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Boards;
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

        var board = await boards.FindAsync(id, cancellationToken);

        if (board is null)
        {
            logger.NotFound(Operation, id);
            return BoardErrors.NotFound(id);
        }

        var added = await components.GetByIdsAsync(request.AddComponentIds.ToList(), cancellationToken);
        var missing = Selection.Missing(request.AddComponentIds, added);

        if (missing.Count > 0)
        {
            logger.MissingSelection(Operation, missing);
            return ComponentErrors.NotFound(missing);
        }

        var total = await boards.CountComponentsAsync(id, cancellationToken);
        await boards.LoadComponentsAsync(board, [.. request.AddComponentIds, .. request.RemoveComponentIds], cancellationToken);
        var loaded = board.Components.Count;
        board.ChangeComponents(added, request.RemoveComponentIds);

        if (total - loaded + board.Components.Count == 0)
        {
            var empty = InputGuard.Invalid("A board needs at least one component.");
            logger.InvalidInput(Operation, empty.Reasons);
            return empty;
        }

        board.Description = request.Description;
        board.Length = request.Length;
        board.Width = request.Width;
        logger.Saving(Operation);
        await boards.SaveChangesAsync(cancellationToken);

        LogBoardUpdated(id, request.AddComponentIds.Count, request.RemoveComponentIds.Count);
        return new IdResponse(id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Board {BoardId} was updated ({Added} components to add, {Removed} to remove)")]
    private partial void LogBoardUpdated(Guid boardId, int added, int removed);
}
