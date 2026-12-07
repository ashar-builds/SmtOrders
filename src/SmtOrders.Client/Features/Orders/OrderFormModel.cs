using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Client.Features.Orders;

public sealed class OrderFormModel
{
    public string? Description { get; set; }

    [Required(ErrorMessage = "Choose the order date and time.")]
    public DateTime? OrderDate { get; set; }

    [AllowNull]
    public IEnumerable<Guid> BoardIds
    {
        get;
        set => field = value ?? [];
    } = [];

    public static OrderFormModel From(OrderResponse? order, TimeProvider clock)
    {
        if (order is null)
        {
            var now = clock.GetLocalNow().DateTime;
            return new OrderFormModel { OrderDate = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0, DateTimeKind.Local) };
        }

        return new OrderFormModel
        {
            Description = order.Description,
            OrderDate = order.OrderDate.LocalDateTime,
            BoardIds = order.Boards.Select(board => board.Id).ToList(),
        };
    }

    public CreateOrderRequest ToCreateRequest() =>
        new() { Description = Description ?? string.Empty, OrderDate = ToOffset(), BoardIds = BoardIds.ToList() };

    public UpdateOrderRequest ToUpdateRequest() =>
        new() { Description = Description ?? string.Empty, OrderDate = ToOffset(), BoardIds = BoardIds.ToList() };

    private DateTimeOffset ToOffset() =>
        OrderDate is { } date ? new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Local)) : default;
}
