using Microsoft.Extensions.Time.Testing;
using SmtOrders.Client.Features.Boards;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Features.Orders;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Client.Tests.Features;

[TestClass]
public sealed class FormModelTests
{
    private static readonly Guid ComponentId = Guid.CreateVersion7();

    private static readonly Guid BoardId = Guid.CreateVersion7();

    [TestMethod]
    public void ComponentForm_ForANewComponent_StartsWithAQuantityOfOne()
    {
        var model = ComponentFormModel.From(null);

        Assert.IsNull(model.Description);
        Assert.AreEqual(1, model.Quantity);
    }

    [TestMethod]
    public void ComponentForm_FromAnExistingComponent_RoundTripsIntoBothRequests()
    {
        var model = ComponentFormModel.From(new ComponentResponse(ComponentId, "Resistor", 25));

        Assert.AreEqual(new CreateComponentRequest { Description = "Resistor", Quantity = 25 }, model.ToCreateRequest());
        Assert.AreEqual(new UpdateComponentRequest { Description = "Resistor", Quantity = 25 }, model.ToUpdateRequest());
    }

    [TestMethod]
    public void ComponentForm_WithoutADescription_SendsAnEmptyStringSoTheApiRulesReportIt()
    {
        Assert.AreEqual(string.Empty, new ComponentFormModel().ToCreateRequest().Description);
    }

    [TestMethod]
    public void BoardForm_ForANewBoard_IsEmpty()
    {
        var model = BoardFormModel.From(null);

        Assert.AreEqual(0m, model.Length);
        Assert.IsEmpty(model.ComponentIds);
    }

    [TestMethod]
    public void BoardForm_FromAnExistingBoard_StartsWithNothingToAddOrRemove()
    {
        var model = BoardFormModel.From(new BoardResponse(BoardId, "Main", 120.5m, 80m, 3));

        Assert.AreEqual(3, model.CurrentComponentCount);
        Assert.IsEmpty(model.ComponentIds);
        Assert.IsEmpty(model.RemovedComponentIds);
    }

    [TestMethod]
    public void BoardForm_ToUpdateRequest_SendsWhatToAddAndRemove()
    {
        var removed = Guid.CreateVersion7();
        var model = BoardFormModel.From(new BoardResponse(BoardId, "Main", 120.5m, 80m, 3));
        model.ComponentIds = [ComponentId];
        model.RemovedComponentIds.Add(removed);

        var update = model.ToUpdateRequest();

        CollectionAssert.AreEqual(new[] { ComponentId }, update.AddComponentIds.ToArray());
        CollectionAssert.AreEqual(new[] { removed }, update.RemoveComponentIds.ToArray());
    }

    [TestMethod]
    public void BoardForm_RemovingEveryComponent_IsInvalidUntilOneIsAdded()
    {
        var model = BoardFormModel.From(new BoardResponse(BoardId, "Main", 120.5m, 80m, 1));
        model.RemovedComponentIds.Add(Guid.CreateVersion7());
        var context = new System.ComponentModel.DataAnnotations.ValidationContext(model);

        var invalid = Assert.ContainsSingle(model.Validate(context));
        model.ComponentIds = [ComponentId];

        Assert.AreEqual("A board needs at least one component.", invalid.ErrorMessage);
        Assert.IsEmpty(model.Validate(context));
    }

    [TestMethod]
    public void OrderForm_ForANewOrder_DefaultsTheDateToTheCurrentLocalMinute()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 4, 9, 30, 45, TimeSpan.Zero));

        var model = OrderFormModel.From(null, clock);

        Assert.AreEqual(new DateTime(2026, 12, 4, 9, 30, 0), model.OrderDate);
        Assert.IsEmpty(model.BoardIds);
    }

    [TestMethod]
    public void OrderForm_FromAnExistingOrder_ShowsTheDateInLocalTimeAndCountsItsBoards()
    {
        var placed = new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero);

        var model = OrderFormModel.From(new OrderResponse(Guid.CreateVersion7(), "Batch", placed, 2), TimeProvider.System);

        Assert.AreEqual(placed.LocalDateTime, model.OrderDate);
        Assert.AreEqual(2, model.CurrentBoardCount);
        Assert.IsEmpty(model.BoardIds);
    }

    [TestMethod]
    public void OrderForm_ToRequests_SendTheLocalDateAsAnOffsetTimestampOfTheSameInstant()
    {
        var local = new DateTime(2026, 12, 6, 14, 15, 0);
        var model = new OrderFormModel { Description = "Batch", OrderDate = local, BoardIds = [BoardId] };

        var create = model.ToCreateRequest();
        var update = model.ToUpdateRequest();

        Assert.AreEqual(local, create.OrderDate.LocalDateTime);
        Assert.AreEqual(create.OrderDate, update.OrderDate);
        CollectionAssert.AreEqual(new[] { BoardId }, update.AddBoardIds.ToArray());
    }

    [TestMethod]
    public void OrderForm_WithoutADate_SendsTheDefaultDateSoTheFormRuleReportsIt()
    {
        var request = new OrderFormModel { Description = "Batch", OrderDate = null }.ToCreateRequest();

        Assert.AreEqual(default, request.OrderDate);
    }
}
