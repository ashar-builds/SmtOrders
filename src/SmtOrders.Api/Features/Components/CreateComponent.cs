using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Common.Validation;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;

namespace SmtOrders.Api.Features.Components;

/// <summary>Payload for creating a component.</summary>
public sealed record CreateComponentRequest
{
    /// <summary>The identifier of the board the component is mounted on.</summary>
    public required Guid BoardId { get; init; }

    /// <summary>The description of the component.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>How many of this component are placed on the board.</summary>
    [Quantity]
    public required int Quantity { get; init; }
}

public sealed partial class CreateComponentHandler(
    IComponentRepository components,
    IBoardRepository boards,
    ILogger<CreateComponentHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(CreateComponentRequest request, CancellationToken cancellationToken)
    {
        if (!await boards.ExistsAsync(request.BoardId, cancellationToken))
        {
            return BoardErrors.NotFound(request.BoardId);
        }

        var component = new Component
        {
            BoardId = request.BoardId,
            Description = request.Description,
            Quantity = request.Quantity,
        };

        components.Add(component);
        await components.SaveChangesAsync(cancellationToken);

        LogComponentCreated(component.Id, component.BoardId);
        return new IdResponse(component.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Component {ComponentId} was created for board {BoardId}")]
    private partial void LogComponentCreated(Guid componentId, Guid boardId);
}
