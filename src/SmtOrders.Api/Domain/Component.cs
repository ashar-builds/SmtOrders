namespace SmtOrders.Api.Domain;

public sealed class Component : IEntity
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Description { get; set; }

    public required int Quantity { get; set; }

    public ICollection<Board> Boards { get; } = [];
}
