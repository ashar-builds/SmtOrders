using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Domain;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Components;

public sealed partial class CreateComponentHandler(IComponentRepository repository, ILogger<CreateComponentHandler> logger) : IHandler
{
    private const string Operation = "Creating a component";

    public async Task<Result<IdResponse>> HandleAsync(CreateComponentRequest request, CancellationToken cancellationToken)
    {
        logger.Started(Operation);

        if (InputGuard.Request(request) is { } invalid)
        {
            logger.InvalidInput(Operation, invalid.Reasons);
            return invalid;
        }

        var component = new Component { Description = request.Description, Quantity = request.Quantity };

        repository.Add(component);
        logger.Saving(Operation);
        await repository.SaveChangesAsync(cancellationToken);

        LogComponentCreated(component.Id);
        return new IdResponse(component.Id);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Component {ComponentId} was created")]
    private partial void LogComponentCreated(Guid componentId);
}
