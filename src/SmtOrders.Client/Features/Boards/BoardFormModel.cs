using System.Diagnostics.CodeAnalysis;
using SmtOrders.Contracts.Boards;

namespace SmtOrders.Client.Features.Boards;

public sealed class BoardFormModel
{
    public string? Description { get; set; }

    public decimal Length { get; set; }

    public decimal Width { get; set; }

    [AllowNull]
    public IEnumerable<Guid> ComponentIds
    {
        get;
        set => field = value ?? [];
    } = [];

    public static BoardFormModel From(BoardResponse? board) =>
        board is null
            ? new BoardFormModel()
            : new BoardFormModel
            {
                Description = board.Description,
                Length = board.Length,
                Width = board.Width,
                ComponentIds = board.Components.Select(component => component.Id).ToList(),
            };

    public CreateBoardRequest ToCreateRequest() =>
        new() { Description = Description ?? string.Empty, Length = Length, Width = Width, ComponentIds = ComponentIds.ToList() };

    public UpdateBoardRequest ToUpdateRequest() =>
        new() { Description = Description ?? string.Empty, Length = Length, Width = Width, ComponentIds = ComponentIds.ToList() };
}
