using SmtOrders.Api.Common.Results;
using SmtOrders.Api.Domain;

namespace SmtOrders.Api.Features.Boards;

internal static class BoardErrors
{
    public static NotFoundError NotFound(Guid id) => new($"Board {id} was not found.");

    public static ConflictError HasComponents(Board board) => new(
        "The board cannot be deleted because components are associated with it.",
        board.Components
            .Select(component => $"Component {component.Id} ('{component.Description}', quantity {component.Quantity}) is mounted on this board.")
            .ToList());
}
