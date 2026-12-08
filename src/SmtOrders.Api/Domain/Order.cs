namespace SmtOrders.Api.Domain;

public sealed class Order : IEntity
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Description { get; set; }

    public required DateTimeOffset OrderDate { get; set; }

    public ICollection<Board> Boards { get; } = [];

    public void ChangeBoards(IEnumerable<Board> add, IReadOnlyCollection<Guid> removeIds) => Boards.Change(add, removeIds);
}
