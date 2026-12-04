using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Common.Validation;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Components;

/// <summary>Payload for updating a component. Which boards use it is decided by the boards, not here.</summary>
public sealed record UpdateComponentRequest
{
    /// <summary>The new description of the component.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The new number of this component placed on the board.</summary>
    [Quantity]
    public required int Quantity { get; init; }
}

public sealed partial class UpdateComponentHandler(IComponentRepository repository, ILogger<UpdateComponentHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(Guid id, UpdateComponentRequest request, CancellationToken cancellationToken)
    {
        if (InputGuard.Combine(InputGuard.Id(id, nameof(id)), InputGuard.Request(request)) is { } invalid)
        {
            return invalid;
        }

        var component = await repository.FindAsync(id, cancellationToken);

        if (component is null)
        {
            return ComponentErrors.NotFound(id);
        }

        component.Description = request.Description;
        component.Quantity = request.Quantity;
        await repository.SaveChangesAsync(cancellationToken);

        LogComponentUpdated(component.Id);
        return new IdResponse(component.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Component {ComponentId} was updated")]
    private partial void LogComponentUpdated(Guid componentId);
}
