using System.Net;
using AngleSharp.Dom;
using Bunit;
using SmtOrders.Client.Features.Boards;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Features.Orders;
using SmtOrders.Client.Tests.Support;

namespace SmtOrders.Client.Tests.Features;

[TestClass]
public sealed class FormDialogTests : ClientComponentTests
{
    private static readonly Guid ComponentId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090cea01");

    private static readonly Guid BoardId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090ceb01");

    private static readonly Guid OrderId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090cec01");

    public FormDialogTests()
    {
        var component = Json.Component(ComponentId, "Resistor", 25);
        var board = Json.Board(BoardId, "Main", 120.5m, 80m, component);
        Server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List(component));
        Server.Respond(HttpMethod.Get, "/api/boards", HttpStatusCode.OK, Json.List(board));
        Server.Respond(HttpMethod.Get, "/api/orders", HttpStatusCode.OK, Json.List(Json.Order(OrderId, "Batch", "2026-12-04T08:00:00+00:00", board)));
    }

    private IElement SaveButton => Hosts.Find("button[type=submit]");

    private void Open<TPage>(string button)
        where TPage : Microsoft.AspNetCore.Components.IComponent
    {
        var cut = Render<TPage>();
        cut.WaitForElement(button).Click();
        Hosts.WaitForElement("[role=dialog] form");
    }

    private void OpenNewComponent() => Open<ComponentsPage>("button:contains('New component')");

    private void SubmitDialog() => Hosts.Find("[role=dialog] form").Submit();

    private void AssertSaveDisabled(bool disabled) =>
        Hosts.WaitForAssertion(() => Assert.AreEqual(disabled, SaveButton.HasAttribute("disabled")));

    private void AssertEveryLabelIsMarkedRequired(int fields) =>
        Hosts.WaitForAssertion(() =>
        {
            var labels = Hosts.FindAll("[role=dialog] label").Select(label => label.TextContent.Trim()).ToList();
            Assert.HasCount(fields, labels);
            Assert.IsTrue(labels.All(label => label.EndsWith(" *", StringComparison.Ordinal)), string.Join(", ", labels));
        });

    [TestMethod]
    public void NewComponent_MarksTheFieldsRequiredAndDisablesSave()
    {
        OpenNewComponent();

        AssertEveryLabelIsMarkedRequired(2);
        AssertSaveDisabled(true);
    }

    [TestMethod]
    public void NewBoard_MarksTheFieldsRequiredAndDisablesSave()
    {
        Open<BoardsPage>("button:contains('New board')");

        AssertEveryLabelIsMarkedRequired(4);
        AssertSaveDisabled(true);
    }

    [TestMethod]
    public void NewOrder_MarksTheFieldsRequiredAndDisablesSave()
    {
        Open<OrdersPage>("button:contains('New order')");

        AssertEveryLabelIsMarkedRequired(3);
        AssertSaveDisabled(true);
    }

    [TestMethod]
    public async Task Save_FollowsTheValidityOfTheFormAndExplainsWhatIsWrong()
    {
        OpenNewComponent();

        await SetTextAsync("Description", "Capacitor");
        AssertSaveDisabled(false);

        await SetTextAsync("Description", string.Empty);
        AssertSaveDisabled(true);
        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Markup, "The Description field is required."));

        await SetTextAsync("Description", "Capacitor");
        AssertSaveDisabled(false);
        Hosts.WaitForAssertion(() => Assert.DoesNotContain("The Description field is required.", Hosts.Markup));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(".")]
    public async Task NumberBoxWithoutANumber_DisablesSaveAndSendsNothing(string text)
    {
        OpenNewComponent();
        await SetTextAsync("Description", "Capacitor");
        AssertSaveDisabled(false);

        TypeIntoNumber<int>("Quantity", text);

        AssertSaveDisabled(true);
        SubmitDialog();
        Assert.IsEmpty(Server.RequestsTo(HttpMethod.Post, "/api/components"));
    }

    [TestMethod]
    public async Task EditBoard_AfterClearingTheDescriptionAndRemovingTheOnlyComponent_StaysInTheDialog()
    {
        Open<BoardsPage>("button[aria-label='Edit Main']");
        AssertSaveDisabled(false);

        await SetTextAsync("Description", string.Empty);
        Hosts.WaitForElement("button[aria-label='Remove Resistor']").Click();
        SubmitDialog();

        AssertSaveDisabled(true);
        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Markup, "A board needs at least one component."));
        Assert.IsEmpty(Server.RequestsTo(HttpMethod.Put, $"/api/boards/{BoardId}"));

        Hosts.Find("button[aria-label='Keep Resistor']").Click();
        await SetTextAsync("Description", "Main");
        AssertSaveDisabled(false);
    }

    [TestMethod]
    public void EditOrder_AfterRemovingTheOnlyBoard_StaysInTheDialog()
    {
        Open<OrdersPage>("button[aria-label='Edit Batch']");
        AssertSaveDisabled(false);

        Hosts.WaitForElement("button[aria-label='Remove Main']").Click();
        SubmitDialog();

        AssertSaveDisabled(true);
        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Markup, "An order needs at least one board."));
        Assert.IsEmpty(Server.RequestsTo(HttpMethod.Put, $"/api/orders/{OrderId}"));
    }

    [TestMethod]
    public async Task Save_WhileInProgress_ShowsTheLoadingStateAndSendsOnce()
    {
        var gate = Server.Hold(HttpMethod.Post, "/api/components", HttpStatusCode.Created, Json.Id(Guid.CreateVersion7()));
        OpenNewComponent();
        await SetTextAsync("Description", "Capacitor");

        var first = Hosts.Find("[role=dialog] form").SubmitAsync();
        Hosts.WaitForAssertion(() => StringAssert.Contains(SaveButton.TextContent, "Saving..."));
        AssertSaveDisabled(true);
        SubmitDialog();

        gate.SetResult();
        await first;
        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[role=dialog]")));
        Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Post, "/api/components"));
    }

    [TestMethod]
    public async Task Delete_WhileInProgress_ShowsTheLoadingStateAndSendsOnce()
    {
        var gate = Server.Hold(HttpMethod.Delete, $"/api/components/{ComponentId}", HttpStatusCode.NoContent);
        var cut = Render<ComponentsPage>();
        cut.WaitForElement("button[aria-label='Delete Resistor']").Click();
        IElement DeleteButton() => Hosts.FindAll("[role=alertdialog] button")[^1];

        Hosts.WaitForElement("[role=alertdialog] button");
        var first = DeleteButton().ClickAsync();
        Hosts.WaitForAssertion(() => StringAssert.Contains(DeleteButton().TextContent, "Deleting..."));
        Assert.IsTrue(DeleteButton().HasAttribute("disabled"));
        DeleteButton().Click();

        gate.SetResult();
        await first;
        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[role=alertdialog]")));
        Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Delete, $"/api/components/{ComponentId}"));
    }
}
