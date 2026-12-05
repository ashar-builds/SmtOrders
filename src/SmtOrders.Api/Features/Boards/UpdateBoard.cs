using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Domain;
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
    public async Task<Result<IdResponse>> HandleAsync(Guid id, UpdateBoardRequest request, CancellationToken cancellationToken)
    {
        if (InputGuard.Combine(InputGuard.Id(id, nameof(id)), InputGuard.Request(request)) is { } invalid)
        {
            return invalid;
        }

        var board = await boards.GetWithComponentsAsync(id, cancellationToken);

        if (board is null)
        {
            return BoardErrors.NotFound(id);
        }

        var selected = await components.GetByIdsAsync(request.ComponentIds.ToList(), cancellationToken);
        var missing = Selection.Missing(request.ComponentIds, selected);

        if (missing.Count > 0)
        {
            return ComponentErrors.NotFound(missing);
        }

        board.Description = request.Description;
        board.Length = request.Length;
        board.Width = request.Width;
        board.ReplaceComponents(selected);
        await boards.SaveChangesAsync(cancellationToken);

        LogBoardUpdated(board.Id, selected.Count);
        return new IdResponse(board.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Board {BoardId} was updated and now uses {ComponentCount} components")]
    private partial void LogBoardUpdated(Guid boardId, int componentCount);
}
