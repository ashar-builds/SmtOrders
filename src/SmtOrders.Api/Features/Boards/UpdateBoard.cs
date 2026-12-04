using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Common.Validation;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Boards;

/// <summary>Payload for updating a board. The order the board belongs to cannot be changed.</summary>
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
}

public sealed partial class UpdateBoardHandler(IBoardRepository repository, ILogger<UpdateBoardHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(Guid id, UpdateBoardRequest request, CancellationToken cancellationToken)
    {
        var board = await repository.FindAsync(id, cancellationToken);

        if (board is null)
        {
            return BoardErrors.NotFound(id);
        }

        board.Description = request.Description;
        board.Length = request.Length;
        board.Width = request.Width;
        await repository.SaveChangesAsync(cancellationToken);

        LogBoardUpdated(board.Id);
        return new IdResponse(board.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Board {BoardId} was updated")]
    private partial void LogBoardUpdated(Guid boardId);
}
