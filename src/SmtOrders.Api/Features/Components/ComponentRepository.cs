using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SmtOrders.Api.Common.Persistence;
using SmtOrders.Api.Domain;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;

namespace SmtOrders.Api.Features.Components;

public sealed class ComponentRepository(AppDbContext context) : Repository<Component>(context), IComponentRepository
{
    private static readonly Expression<Func<Component, ComponentResponse>> Summary =
        component => new ComponentResponse(component.Id, component.Description, component.Quantity);

    public Task<PagedResponse<ComponentResponse>> GetPageAsync(ComponentQuery query, CancellationToken cancellationToken)
    {
        var components = Set.AsNoTracking();

        if (query.BoardId is { } boardId)
        {
            components = components.Where(component => component.Boards.Any(board => board.Id == boardId));
        }

        if (PagingExtensions.ContainsPattern(query.Search) is { } pattern)
        {
            components = components.Where(component => EF.Functions.Like(component.Description, pattern, PagingExtensions.LikeEscape));
        }

        var descending = query.Descending ?? false;
        var sorted = query.SortBy switch
        {
            ComponentSortField.Quantity => components.Sorted(component => component.Quantity, descending),
            _ => components.Sorted(component => component.Description, descending),
        };

        return sorted.ThenBy(component => component.Id).Select(Summary).ToPageAsync(query, cancellationToken);
    }

    public Task<ComponentResponse?> GetSummaryAsync(Guid id, CancellationToken cancellationToken) =>
        Set.AsNoTracking().Where(component => component.Id == id).Select(Summary).FirstOrDefaultAsync(cancellationToken);

    public Task<bool> IsUsedByABoardAsync(Guid id, CancellationToken cancellationToken) =>
        Set.AnyAsync(component => component.Id == id && component.Boards.Any(), cancellationToken);
}
