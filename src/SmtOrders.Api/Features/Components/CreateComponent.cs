using System.ComponentModel.DataAnnotations;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Common.Validation;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Components;

/// <summary>Payload for creating a component. A component is created on its own and selected by boards afterwards.</summary>
public sealed record CreateComponentRequest
{
    /// <summary>The description of the component.</summary>
    [Required, MaxLength(DomainRules.DescriptionMaxLength)]
    public required string Description { get; init; }

    /// <summary>The quantity recorded for the component.</summary>
    [Quantity]
    public required int Quantity { get; init; }
}

public sealed partial class CreateComponentHandler(IComponentRepository repository, ILogger<CreateComponentHandler> logger) : IHandler
{
    public async Task<Result<IdResponse>> HandleAsync(CreateComponentRequest request, CancellationToken cancellationToken)
    {
        if (InputGuard.Request(request) is { } invalid)
        {
            return invalid;
        }

        var component = new Component { Description = request.Description, Quantity = request.Quantity };

        repository.Add(component);
        await repository.SaveChangesAsync(cancellationToken);

        LogComponentCreated(component.Id);
        return new IdResponse(component.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Component {ComponentId} was created")]
    private partial void LogComponentCreated(Guid componentId);
}
