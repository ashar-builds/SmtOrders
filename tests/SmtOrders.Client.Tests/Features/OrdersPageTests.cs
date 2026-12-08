using System.Net;
using System.Text.Json;
using Bunit;
using SmtOrders.Client.Features.Orders;
using SmtOrders.Client.Tests.Support;

namespace SmtOrders.Client.Tests.Features;

[TestClass]
public sealed class OrdersPageTests : ClientComponentTests
{
    private static readonly Guid ResistorId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090cea01");

    private static readonly Guid MainBoardId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090ceb01");

    private static readonly Guid PowerBoardId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090ceb02");

    private static readonly Guid FirstOrderId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090cec01");

    private static readonly Guid SecondOrderId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090cec02");

    private static string MainBoard => Json.Board(MainBoardId, "Main control board", 120.5m, 80m, Json.Component(ResistorId, "Resistor 10k", 25));

    private static string PowerBoard => Json.Board(PowerBoardId, "Power board", 90m, 60.25m);

    private void ServeOrders() =>
        Server.Respond(HttpMethod.Get, "/api/orders", HttpStatusCode.OK, Json.List(
            Json.Order(FirstOrderId, "Batch 42", "2026-12-04T08:00:00+00:00", MainBoard, PowerBoard),
            Json.Order(SecondOrderId, "Batch 43", "2026-12-05T09:30:00+00:00", PowerBoard)));

    private void ServeBoards() =>
        Server.Respond(HttpMethod.Get, "/api/boards", HttpStatusCode.OK, Json.List(MainBoard, PowerBoard));

    private IRenderedComponent<OrdersPage> RenderLoaded()
    {
        ServeOrders();
        ServeBoards();
        var cut = Render<OrdersPage>();
        cut.WaitForAssertion(() => Assert.HasCount(2, cut.FindAll("table tbody tr")));
        return cut;
    }

    private void SubmitDialog() => Hosts.WaitForElement("[role=dialog] form").Submit();

    [TestMethod]
    public void Render_ListsTheOrdersWithTheirBoardCounts()
    {
        var cut = RenderLoaded();

        var rows = cut.FindAll("table tbody tr");
        StringAssert.Contains(rows[0].TextContent, "Batch 42");
        StringAssert.Contains(rows[0].TextContent, "2");
        StringAssert.Contains(rows[1].TextContent, "Batch 43");
    }

    [TestMethod]
    public void Render_WithNoOrders_ShowsTheEmptyState()
    {
        Server.Respond(HttpMethod.Get, "/api/orders", HttpStatusCode.OK, Json.List());

        var cut = Render<OrdersPage>();

        cut.WaitForAssertion(() => StringAssert.Contains(cut.Find("[data-testid=empty]").TextContent, "No orders yet"));
    }

    [TestMethod]
    public void Render_WhenTheServerFails_ShowsAProblemWithRetry()
    {
        Server.Respond(HttpMethod.Get, "/api/orders", HttpStatusCode.InternalServerError);

        var cut = Render<OrdersPage>();

        cut.WaitForAssertion(() => Assert.IsNotNull(cut.Find("[data-testid=problem-alert] button")));
    }

    [TestMethod]
    public void View_LoadsTheBoardsThenTheComponentsOfTheBoardThatIsOpened()
    {
        var cut = RenderLoaded();
        Server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List(Json.Component(ResistorId, "Resistor 10k", 25)));
        Assert.IsEmpty(Server.RequestsTo(HttpMethod.Get, "/api/boards"));

        cut.Find("button[aria-label='View Batch 42']").Click();

        Hosts.WaitForAssertion(() =>
        {
            var detail = Hosts.Find("[data-testid=order-detail]").TextContent;
            StringAssert.Contains(detail, "Boards (2)");
            StringAssert.Contains(detail, "Main control board");
            StringAssert.Contains(detail, "Power board");
        });
        StringAssert.EndsWith(Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Get, "/api/boards")).PathAndQuery, $"orderId={FirstOrderId}");
        Assert.IsEmpty(Server.RequestsTo(HttpMethod.Get, "/api/components"));

        Hosts.Find("button[aria-label='Show the components of Main control board']").Click();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Find("[data-testid=order-detail]").TextContent, "Resistor 10k"));
        StringAssert.EndsWith(Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Get, "/api/components")).PathAndQuery, $"boardId={MainBoardId}");
    }

    [TestMethod]
    public async Task Create_SendsTheSelectedBoardIdsAndTheChosenDate()
    {
        var cut = RenderLoaded();
        Server.Respond(HttpMethod.Post, "/api/orders", HttpStatusCode.Created, Json.Id(Guid.CreateVersion7()));

        cut.Find("button:contains('New order')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        await SetTextAsync("Description", "Batch 44");
        await SetDateAsync("Order date", new DateTime(2026, 12, 6, 14, 15, 0, DateTimeKind.Local));
        await SetSelectionAsync("Boards", MainBoardId, PowerBoardId);
        SubmitDialog();

        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[role=dialog]")));
        var body = JsonElement.Parse(Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Post, "/api/orders")).Body!);
        Assert.AreEqual("Batch 44", body.GetProperty("description").GetString());
        Assert.AreEqual(new DateTime(2026, 12, 6, 14, 15, 0), body.GetProperty("orderDate").GetDateTimeOffset().LocalDateTime);
        CollectionAssert.AreEqual(new[] { MainBoardId, PowerBoardId }, body.GetProperty("boardIds").EnumerateArray().Select(id => id.GetGuid()).ToArray());
        cut.WaitForAssertion(() => Assert.HasCount(2, Server.RequestsTo(HttpMethod.Get, "/api/orders")));
        Toasts.WaitForAssertion(() => StringAssert.Contains(Toasts.Markup, "The order was created."));
    }

    [TestMethod]
    public void Create_DefaultsTheOrderDateToTheCurrentMinute()
    {
        var cut = RenderLoaded();

        cut.Find("button:contains('New order')").Click();
        Hosts.WaitForElement("[role=dialog] form");

        var picker = Hosts.FindComponent<BlazorBlueprint.Components.BbFormFieldDateTimePicker>();
        Assert.AreEqual(new DateTime(2026, 12, 4, 9, 30, 0), picker.Instance.Value);
    }

    [TestMethod]
    public void Create_LoadsTheBoardChoicesOnlyWhenThePickerIsOpened()
    {
        var cut = RenderLoaded();
        cut.Find("button:contains('New order')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        Assert.IsEmpty(Server.RequestsTo(HttpMethod.Get, "/api/boards"));

        OpenPicker();

        Hosts.WaitForAssertion(() => Assert.HasCount(2, Hosts.FindComponent<BlazorBlueprint.Components.BbFormFieldMultiSelect<Guid>>().Instance.Options!));
    }

    [TestMethod]
    public async Task Create_WithoutABoard_ShowsTheMessageAndSendsNothing()
    {
        var cut = RenderLoaded();

        cut.Find("button:contains('New order')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        await SetTextAsync("Description", "No boards");
        SubmitDialog();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Markup, "must contain at least one id"));
        Assert.IsEmpty(Server.RequestsTo(HttpMethod.Post, "/api/orders"));
    }

    [TestMethod]
    public async Task Create_WithoutADate_AsksForTheDate()
    {
        var cut = RenderLoaded();

        cut.Find("button:contains('New order')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        await SetTextAsync("Description", "No date");
        await SetDateAsync("Order date", null);
        await SetSelectionAsync("Boards", MainBoardId);
        SubmitDialog();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Markup, "Choose the order date and time."));
        Assert.IsEmpty(Server.RequestsTo(HttpMethod.Post, "/api/orders"));
    }

    [TestMethod]
    public void Create_WhenTheBoardsCannotBeLoaded_ShowsAProblemInsideTheDialog()
    {
        ServeOrders();
        Server.Respond(HttpMethod.Get, "/api/boards", HttpStatusCode.InternalServerError);
        var cut = Render<OrdersPage>();
        cut.WaitForAssertion(() => Assert.HasCount(2, cut.FindAll("table tbody tr")));
        cut.Find("button:contains('New order')").Click();
        Hosts.WaitForElement("[role=dialog] form");

        OpenPicker();

        Hosts.WaitForAssertion(() => Assert.IsNotNull(Hosts.Find("[role=dialog] [data-testid=problem-alert]")));
    }

    [TestMethod]
    public void Edit_ListsTheCurrentBoardsAndPutsWhatToRemove()
    {
        var cut = RenderLoaded();
        Server.Respond(HttpMethod.Put, $"/api/orders/{FirstOrderId}", HttpStatusCode.OK, Json.Id(FirstOrderId));

        cut.Find("button[aria-label='Edit Batch 42']").Click();
        Hosts.WaitForElement("button[aria-label='Remove Power board']").Click();
        SubmitDialog();

        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[role=dialog]")));
        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Put, $"/api/orders/{FirstOrderId}"));
        StringAssert.Contains(request.Body, "\"addBoardIds\":[]");
        StringAssert.Contains(request.Body, $"\"removeBoardIds\":[\"{PowerBoardId}\"]");
    }

    [TestMethod]
    public void Delete_AfterConfirmation_DeletesAndReloads()
    {
        var cut = RenderLoaded();
        Server.Respond(HttpMethod.Delete, $"/api/orders/{SecondOrderId}", HttpStatusCode.NoContent);

        cut.Find("button[aria-label='Delete Batch 43']").Click();
        var dialog = Hosts.WaitForElement("[role=alertdialog]");
        StringAssert.Contains(dialog.TextContent, "only released from this order");
        Hosts.Find("[role=alertdialog] button:contains('Delete')").Click();

        cut.WaitForAssertion(() => Assert.HasCount(2, Server.RequestsTo(HttpMethod.Get, "/api/orders")));
        Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Delete, $"/api/orders/{SecondOrderId}"));
    }

    [TestMethod]
    public void Delete_WhenTheOrderIsGone_ShowsTheNotFoundProblem()
    {
        var cut = RenderLoaded();
        Server.Problem(HttpMethod.Delete, $"/api/orders/{SecondOrderId}", HttpStatusCode.NotFound, $"Order {SecondOrderId} was not found.");

        cut.Find("button[aria-label='Delete Batch 43']").Click();
        Hosts.WaitForElement("[role=alertdialog]");
        Hosts.Find("[role=alertdialog] button:contains('Delete')").Click();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Find("[role=alertdialog] [data-testid=problem-alert]").TextContent, "was not found"));
    }
}
