using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Common.Validation;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Components;

namespace SmtOrders.Api.Features.Boards;

/// <summary>Payload for creating a board from existing components.</summary>
public sealed record CreateBoardRequest
{
    /// <summary>The description of the board.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The length of the board in millimetres.</summary>
    [Dimension]
    public required decimal Length { get; init; }

    /// <summary>The width of the board in millimetres.</summary>
    [Dimension]
    public required decimal Width { get; init; }

    /// <summary>The identifiers of the existing components the board uses. At least one, without duplicates.</summary>
    [DistinctNonEmpty]
    public required IReadOnlyList<Guid> ComponentIds { get; init; }
}

public sealed partial class CreateBoardHandler(
    IBoardRepository boards,
    IComponentRepository components,
    ILogger<CreateBoardHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(CreateBoardRequest request, CancellationToken cancellationToken)
    {
        if (InputGuard.Request(request) is { } invalid)
        {
            return invalid;
        }

        var selected = await components.GetByIdsAsync(request.ComponentIds.ToList(), cancellationToken);
        var missing = Selection.Missing(request.ComponentIds, selected);

        if (missing.Count > 0)
        {
            return ComponentErrors.NotFound(missing);
        }

        var board = new Board
        {
            Description = request.Description,
            Length = request.Length,
            Width = request.Width,
        };
        board.ReplaceComponents(selected);

        boards.Add(board);
        await boards.SaveChangesAsync(cancellationToken);

        LogBoardCreated(board.Id, selected.Count);
        return new IdResponse(board.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Board {BoardId} was created with {ComponentCount} components")]
    private partial void LogBoardCreated(Guid boardId, int componentCount);
}
