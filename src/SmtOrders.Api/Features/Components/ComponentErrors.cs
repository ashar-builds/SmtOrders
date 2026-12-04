using SmtOrders.Api.Common.Results;

namespace SmtOrders.Api.Features.Components;

internal static class ComponentErrors
{
    public static NotFoundError NotFound(Guid id) => new($"Component {id} was not found.");
}
