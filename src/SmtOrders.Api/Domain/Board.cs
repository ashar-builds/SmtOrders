namespace SmtOrders.Api.Domain;

public sealed class Board : IEntity
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Description { get; set; }

    public required decimal Length { get; set; }

    public required decimal Width { get; set; }

    public ICollection<Order> Orders { get; } = [];

    public ICollection<Component> Components { get; } = [];

    public void ChangeComponents(IEnumerable<Component> add, IReadOnlyCollection<Guid> removeIds) => Components.Change(add, removeIds);
}
