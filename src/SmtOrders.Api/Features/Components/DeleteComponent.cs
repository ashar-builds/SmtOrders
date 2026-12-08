using SmtOrders.Api.Common.Handlers;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Components;

public sealed partial class DeleteComponentHandler(IComponentRepository repository, ILogger<DeleteComponentHandler> logger) : IHandler
{
    private const string Operation = "Deleting a component";

    public async Task<Result<Unit>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Id(id, nameof(id)) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var component = await repository.GetWithBoardsAsync(id, cancellationToken);

        if (component is null)
        {
            logger.NotFound(Operation, id);
            return ComponentErrors.NotFound(id);
        }

        if (component.Boards.Count > 0)
        {
            LogDeleteBlocked(id, component.Boards.Count);
            return ComponentErrors.InUse(component);
        }

        repository.Remove(component);
        logger.Saving(Operation);
        await repository.SaveChangesAsync(cancellationToken);

        LogComponentDeleted(id);
        return Unit.Value;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Component {ComponentId} was deleted")]
    private partial void LogComponentDeleted(Guid componentId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Component {ComponentId} was not deleted because it is used by {BoardCount} boards")]
    private partial void LogDeleteBlocked(Guid componentId, int boardCount);
}
