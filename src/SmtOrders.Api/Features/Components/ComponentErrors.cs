using SmtOrders.Contracts.Results;

namespace SmtOrders.Api.Features.Components;

internal static class ComponentErrors
{
    public static NotFoundError NotFound(Guid id) => new($"Component {id} was not found.");

    public static NotFoundError NotFound(IReadOnlyList<Guid> ids) =>
        new($"Components were not found: {string.Join(", ", ids)}.");

    public static ConflictError InUse() => new("The component cannot be deleted because it is used by boards.", []);
}
