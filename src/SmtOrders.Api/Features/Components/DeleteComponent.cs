using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Features.Components;

public sealed partial class DeleteComponentHandler(IComponentRepository repository, ILogger<DeleteComponentHandler> logger) : IHandler
{
    public async Task<Result<Unit>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        if (InputGuard.Id(id, nameof(id)) is { } invalid)
        {
            return invalid;
        }

        var component = await repository.GetWithBoardsAsync(id, cancellationToken);

        if (component is null)
        {
            return ComponentErrors.NotFound(id);
        }

        if (component.Boards.Count > 0)
        {
            LogDeleteBlocked(id, component.Boards.Count);
            return ComponentErrors.InUse(component);
        }

        repository.Remove(component);
        await repository.SaveChangesAsync(cancellationToken);

        LogComponentDeleted(id);
        return Unit.Value;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Component {ComponentId} was deleted")]
    private partial void LogComponentDeleted(Guid componentId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Component {ComponentId} was not deleted because it is used by {BoardCount} boards")]
    private partial void LogDeleteBlocked(Guid componentId, int boardCount);
}
