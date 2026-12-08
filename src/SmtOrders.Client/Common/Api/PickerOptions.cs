using BlazorBlueprint.Primitives;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Common.Api;

internal static class PickerOptions
{
    /// <summary>Turns a page of items into a page of choices for a picker.</summary>
    public static Result<PagedResponse<SelectOption<Guid>>> ToOptions<T>(
        this Result<PagedResponse<T>> result, Func<T, Guid> id, Func<T, string> label) =>
        result.Match<Result<PagedResponse<SelectOption<Guid>>>>(
            page => new PagedResponse<SelectOption<Guid>>(
                page.Items.Select(item => new SelectOption<Guid>(id(item), label(item))).ToList(),
                page.TotalCount,
                page.Page,
                page.PageSize),
            error => error);
}
