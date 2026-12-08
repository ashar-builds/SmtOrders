using SmtOrders.Contracts.Common;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Client.Features.Orders;

public sealed class OrderFormModel : IValidatableObject
{
    public string? Description { get; set; }

    [Required(ErrorMessage = "Choose the order date and time.")]
    public DateTime? OrderDate { get; set; }

    /// <summary>The boards chosen in the picker: the whole selection of a new order, or what to add to an existing one.</summary>
    [AllowNull]
    public IEnumerable<Guid> BoardIds
    {
        get;
        set => field = value ?? [];
    } = [];

    public ISet<Guid> RemovedBoardIds { get; } = new HashSet<Guid>();

    /// <summary>How many boards the order has now. Zero for a new order.</summary>
    public int CurrentBoardCount { get; init; }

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
            CurrentBoardCount = order.BoardCount,
        };
    }

    public CreateOrderRequest ToCreateRequest() =>
        new() { Description = Description ?? string.Empty, OrderDate = ToOffset(), BoardIds = BoardIds.ToList() };

    public UpdateOrderRequest ToUpdateRequest() =>
        new() { Description = Description ?? string.Empty, OrderDate = ToOffset(), AddBoardIds = BoardIds.ToList(), RemoveBoardIds = RemovedBoardIds.ToList() };

    private DateTimeOffset ToOffset() =>
        OrderDate is { } date ? new DateTimeOffset(DateTime.SpecifyKind(date, DateTimeKind.Local)) : default;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CurrentBoardCount == 0)
        {
            yield break;
        }

        var added = BoardIds.ToList();

        if (CurrentBoardCount - RemovedBoardIds.Count + added.Count <= 0)
        {
            yield return new ValidationResult("An order needs at least one board.", [nameof(BoardIds)]);
        }

        if (added.Exists(RemovedBoardIds.Contains))
        {
            yield return new ValidationResult("A board cannot be both added and removed.", [nameof(BoardIds)]);
        }

        if (added.Count > DomainRules.MaximumSelectionChange || RemovedBoardIds.Count > DomainRules.MaximumSelectionChange)
        {
            yield return new ValidationResult($"Add or remove at most {DomainRules.MaximumSelectionChange} boards at a time.", [nameof(BoardIds)]);
        }
    }
}
