using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Features.Components;

public sealed class GetComponentByIdHandler(IComponentRepository repository) : IHandler
{
    public async Task<Result<ComponentResponse>> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var component = await repository.GetAsync(id, cancellationToken);

        if (component is null)
        {
            return ComponentErrors.NotFound(id);
        }

        return component.ToResponse();
    }
}
