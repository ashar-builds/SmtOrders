using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Components;

internal static class ComponentErrors
{
    public static NotFoundError NotFound(Guid id) => new($"Component {id} was not found.");

    public static NotFoundError NotFound(IReadOnlyList<Guid> ids) =>
        new($"Components were not found: {string.Join(", ", ids)}.");

    public static ConflictError InUse(Component component) => new(
        "The component cannot be deleted because it is used by boards.",
        component.Boards.Select(board => $"Board {board.Id} ('{board.Description}') uses this component.").ToList());
}
