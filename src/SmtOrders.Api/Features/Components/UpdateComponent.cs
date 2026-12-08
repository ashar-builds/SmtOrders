using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Components;

public sealed partial class UpdateComponentHandler(IComponentRepository repository, ILogger<UpdateComponentHandler> logger) : IHandler
{
    private const string Operation = "Updating a component";

    public async Task<Result<IdResponse>> HandleAsync(Guid id, UpdateComponentRequest request, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Combine(InputGuard.Id(id, nameof(id)), InputGuard.Request(request)) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var component = await repository.FindAsync(id, cancellationToken);

        if (component is null)
        {
            logger.NotFound(Operation, id);
            return ComponentErrors.NotFound(id);
        }

        component.Description = request.Description;
        component.Quantity = request.Quantity;
        logger.Saving(Operation);
        await repository.SaveChangesAsync(cancellationToken);

        LogComponentUpdated(component.Id);
        return new IdResponse(component.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Component {ComponentId} was updated")]
    private partial void LogComponentUpdated(Guid componentId);
}
