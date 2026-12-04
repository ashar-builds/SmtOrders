using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Features.Components;

public sealed partial class DeleteComponentHandler(IComponentRepository repository, ILogger<DeleteComponentHandler> logger) : IHandler
{
    public async Task<Result<Unit>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var component = await repository.FindAsync(id, cancellationToken);

        if (component is null)
        {
            return ComponentErrors.NotFound(id);
        }

        repository.Remove(component);
        await repository.SaveChangesAsync(cancellationToken);

        LogComponentDeleted(id);
        return Unit.Value;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Component {ComponentId} was deleted")]
    private partial void LogComponentDeleted(Guid componentId);
}
