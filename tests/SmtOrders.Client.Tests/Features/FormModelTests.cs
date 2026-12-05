using SmtOrders.Client.Features.Boards;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Features.Orders;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Orders;
using Microsoft.Extensions.Time.Testing;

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
    public void BoardForm_FromAnExistingBoard_SelectsItsComponentsAndRoundTripsIntoBothRequests()
    {
        var board = new BoardResponse(BoardId, "Main", 120.5m, 80m, [new ComponentResponse(ComponentId, "Resistor", 25)]);

        var model = BoardFormModel.From(board);

        CollectionAssert.AreEqual(new[] { ComponentId }, model.ComponentIds.ToArray());
        var create = model.ToCreateRequest();
        Assert.AreEqual("Main", create.Description);
        Assert.AreEqual(120.5m, create.Length);
        Assert.AreEqual(80m, create.Width);
        CollectionAssert.AreEqual(new[] { ComponentId }, create.ComponentIds.ToArray());
        CollectionAssert.AreEqual(new[] { ComponentId }, model.ToUpdateRequest().ComponentIds.ToArray());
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
    public void OrderForm_FromAnExistingOrder_ShowsTheDateInLocalTimeAndSelectsItsBoards()
    {
        var placed = new DateTimeOffset(2026, 12, 4, 8, 0, 0, TimeSpan.Zero);
        var order = new OrderResponse(Guid.CreateVersion7(), "Batch", placed, [new BoardResponse(BoardId, "Main", 1m, 1m, [])]);

        var model = OrderFormModel.From(order, TimeProvider.System);

        Assert.AreEqual(placed.LocalDateTime, model.OrderDate);
        CollectionAssert.AreEqual(new[] { BoardId }, model.BoardIds.ToArray());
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
        CollectionAssert.AreEqual(new[] { BoardId }, update.BoardIds.ToArray());
    }

    [TestMethod]
    public void OrderForm_WithoutADate_SendsTheDefaultDateSoTheFormRuleReportsIt()
    {
        var request = new OrderFormModel { Description = "Batch", OrderDate = null }.ToCreateRequest();

        Assert.AreEqual(default, request.OrderDate);
    }
}
