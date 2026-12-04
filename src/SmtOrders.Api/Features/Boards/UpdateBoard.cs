using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Common.Validation;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;

namespace SmtOrders.Api.Features.Boards;

/// <summary>Payload for updating a board. The component selection is replaced as a whole.</summary>
public sealed record UpdateBoardRequest
{
    /// <summary>The new description of the board.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The new length of the board in millimetres.</summary>
    [Dimension]
    public required decimal Length { get; init; }

    /// <summary>The new width of the board in millimetres.</summary>
    [Dimension]
    public required decimal Width { get; init; }

    /// <summary>The identifiers of the components the board uses from now on. Components left out are released.</summary>
    [DistinctNonEmpty]
    public required IReadOnlyList<Guid> ComponentIds { get; init; }
}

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
