using System.Net;
using Bunit;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Tests.Support;

namespace SmtOrders.Client.Tests.Features;

[TestClass]
public sealed class ComponentsPageTests : ClientComponentTests
{
    private static readonly Guid ResistorId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090cea01");

    private static readonly Guid DiodeId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090cea02");

    private void ServeTwoComponents() =>
        Server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK,
            Json.List(Json.Component(ResistorId, "Resistor 10k", 25), Json.Component(DiodeId, "Diode 1N4148", 10)));

    private IRenderedComponent<ComponentsPage> RenderLoaded()
    {
        ServeTwoComponents();
        var cut = Render<ComponentsPage>();
        cut.WaitForAssertion(() => Assert.HasCount(2, cut.FindAll("table tbody tr")));
        return cut;
    }

    private void SubmitDialog()
    {
        Hosts.WaitForElement("[role=dialog] form").Submit();
    }

    [TestMethod]
    public void Render_ListsTheComponentsFromTheApi()
    {
        var cut = RenderLoaded();

        StringAssert.Contains(cut.Markup, "Resistor 10k");
        StringAssert.Contains(cut.Markup, "Diode 1N4148");
    }

    [TestMethod]
    public void Render_WhileLoading_ShowsTheLoadingState()
    {
        var gate = Server.Hold(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List());

        var cut = Render<ComponentsPage>();

        cut.WaitForAssertion(() => StringAssert.Contains(cut.Markup, "Loading"));
        gate.SetResult();
        cut.WaitForAssertion(() => Assert.IsNotNull(cut.Find("[data-testid=empty]")));
    }

    [TestMethod]
    public void Render_WithNoComponents_ShowsTheEmptyState()
    {
        Server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List());

        var cut = Render<ComponentsPage>();

        cut.WaitForAssertion(() => StringAssert.Contains(cut.Find("[data-testid=empty]").TextContent, "No components yet"));
    }

    [TestMethod]
    public void Render_WhenTheServerFails_ShowsAProblemWithRetryThatReloads()
    {
        Server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.InternalServerError);
        var cut = Render<ComponentsPage>();
        cut.WaitForAssertion(() => Assert.IsNotNull(cut.Find("[data-testid=problem-alert]")));

        ServeTwoComponents();
        cut.Find("[data-testid=problem-alert] button").Click();

        cut.WaitForAssertion(() => Assert.HasCount(2, cut.FindAll("table tbody tr")));
        Assert.HasCount(2, Server.RequestsTo(HttpMethod.Get, "/api/components"));
    }

    [TestMethod]
    public void Render_WhenTheServerIsUnreachable_ExplainsThatTheApiCannotBeReached()
    {
        Server.Fail(HttpMethod.Get, "/api/components", new HttpRequestException("down"));

        var cut = Render<ComponentsPage>();

        cut.WaitForAssertion(() => StringAssert.Contains(cut.Find("[data-testid=problem-alert]").TextContent, "cannot be reached"));
    }

    [TestMethod]
    public async Task Dispose_WhileLoading_CancelsTheRequestWithoutError()
    {
        var gate = Server.Hold(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List());
        var cut = Render<ComponentsPage>();

        await DisposeComponentsAsync();
        gate.SetResult();

        Assert.IsNotNull(cut);
    }

    [TestMethod]
    public async Task Dispose_WhileSaving_CancelsTheRequestWithoutError()
    {
        var cut = RenderLoaded();
        var gate = Server.Hold(HttpMethod.Post, "/api/components", HttpStatusCode.Created, Json.Id(Guid.CreateVersion7()));
        cut.Find("button:contains('New component')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        await SetFilledForm();
        SubmitDialog();
        Hosts.WaitForAssertion(() => Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Post, "/api/components")));

        await DisposeComponentsAsync();
        gate.SetResult();
        await Task.Delay(100, CancellationToken.None);

        Assert.IsNotNull(cut);
    }

    [TestMethod]
    public async Task Create_SubmitsTheFormToTheApiClosesTheDialogAndReloads()
    {
        var cut = RenderLoaded();
        Server.Respond(HttpMethod.Post, "/api/components", HttpStatusCode.Created, Json.Id(Guid.CreateVersion7()));

        cut.Find("button:contains('New component')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        await SetTextAsync("Description", "Capacitor 100n");
        await SetNumberAsync("Quantity", 50);
        SubmitDialog();

        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[role=dialog]")));
        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Post, "/api/components"));
        Assert.AreEqual("{\"description\":\"Capacitor 100n\",\"quantity\":50}", request.Body);
        cut.WaitForAssertion(() => Assert.HasCount(2, Server.RequestsTo(HttpMethod.Get, "/api/components")));
        Toasts.WaitForAssertion(() => StringAssert.Contains(Toasts.Markup, "The component was created."));
    }

    [TestMethod]
    public void Create_WithABlankDescription_ShowsTheMessageAndSendsNothing()
    {
        var cut = RenderLoaded();

        cut.Find("button:contains('New component')").Click();
        SubmitDialog();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Markup, "The Description field is required."));
        Assert.IsEmpty(Server.RequestsTo(HttpMethod.Post, "/api/components"));
        Assert.IsNotNull(Hosts.Find("[role=dialog]"));
    }

    [TestMethod]
    public async Task Create_WhenTheApiRejectsAField_ShowsTheMessageUnderTheFieldAndKeepsTheDialogOpen()
    {
        var cut = RenderLoaded();
        Server.Problem(HttpMethod.Post, "/api/components", HttpStatusCode.BadRequest, "One or more validation errors occurred.", Json.Errors("Description", "Already taken."));

        cut.Find("button:contains('New component')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        await SetTextAsync("Description", "Resistor 10k");
        SubmitDialog();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Markup, "Already taken."));
        StringAssert.Contains(Hosts.Find("[data-testid=problem-alert]").TextContent, "Check the highlighted fields.");
        Assert.IsNotNull(Hosts.Find("[role=dialog]"));
    }

    [TestMethod]
    public async Task Create_WhenTheApiIsUnreachable_ShowsAProblemInsideTheDialog()
    {
        var cut = RenderLoaded();
        Server.Fail(HttpMethod.Post, "/api/components", new HttpRequestException("down"));

        cut.Find("button:contains('New component')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        await SetFilledForm();
        SubmitDialog();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Find("[data-testid=problem-alert]").TextContent, "cannot be reached"));
    }

    [TestMethod]
    public async Task Edit_PrefillsTheFormAndPutsTheChanges()
    {
        var cut = RenderLoaded();
        Server.Respond(HttpMethod.Put, $"/api/components/{ResistorId}", HttpStatusCode.OK, Json.Id(ResistorId));

        cut.Find("button[aria-label='Edit Resistor 10k']").Click();
        var form = Hosts.WaitForElement("[role=dialog] form");
        Assert.AreEqual("Resistor 10k", form.QuerySelector("input")!.GetAttribute("value"));
        await SetNumberAsync("Quantity", 30);
        SubmitDialog();

        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[role=dialog]")));
        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Put, $"/api/components/{ResistorId}"));
        Assert.AreEqual("{\"description\":\"Resistor 10k\",\"quantity\":30}", request.Body);
        Toasts.WaitForAssertion(() => StringAssert.Contains(Toasts.Markup, "The component was updated."));
    }

    [TestMethod]
    public void Cancel_ClosesTheDialogWithoutCallingTheApi()
    {
        var cut = RenderLoaded();

        cut.Find("button:contains('New component')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        Hosts.Find("[role=dialog] button:contains('Cancel')").Click();

        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[role=dialog]")));
        Assert.IsEmpty(Server.RequestsTo(HttpMethod.Post, "/api/components"));
    }

    [TestMethod]
    public void Delete_AfterConfirmation_DeletesAndReloads()
    {
        var cut = RenderLoaded();
        Server.Respond(HttpMethod.Delete, $"/api/components/{DiodeId}", HttpStatusCode.NoContent);

        cut.Find("button[aria-label='Delete Diode 1N4148']").Click();
        var dialog = Hosts.WaitForElement("[role=alertdialog]");
        StringAssert.Contains(dialog.TextContent, "Delete Diode 1N4148?");
        Hosts.Find("[role=alertdialog] button:contains('Delete')").Click();

        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[role=alertdialog]")));
        Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Delete, $"/api/components/{DiodeId}"));
        cut.WaitForAssertion(() => Assert.HasCount(2, Server.RequestsTo(HttpMethod.Get, "/api/components")));
    }

    [TestMethod]
    public void Delete_WhenTheComponentIsInUse_ShowsTheReasonsAndKeepsTheDialogOpen()
    {
        var cut = RenderLoaded();
        Server.Problem(HttpMethod.Delete, $"/api/components/{ResistorId}", HttpStatusCode.Conflict, "The component cannot be deleted because it is used by boards.", Json.Reasons("Board A uses this component."));

        cut.Find("button[aria-label='Delete Resistor 10k']").Click();
        Hosts.WaitForElement("[role=alertdialog]");
        Hosts.Find("[role=alertdialog] button:contains('Delete')").Click();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Find("[role=alertdialog] [data-testid=problem-alert]").TextContent, "Board A uses this component."));
        Assert.HasCount(1, Server.RequestsTo(HttpMethod.Get, "/api/components"));
    }

    [TestMethod]
    public void Delete_Cancel_DoesNotCallTheApi()
    {
        var cut = RenderLoaded();

        cut.Find("button[aria-label='Delete Resistor 10k']").Click();
        Hosts.WaitForElement("[role=alertdialog]");
        Hosts.Find("[role=alertdialog] button:contains('Cancel')").Click();

        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[role=alertdialog]")));
        Assert.IsEmpty(Server.Requests.Where(request => request.Method == HttpMethod.Delete));
    }

    private async Task SetFilledForm()
    {
        await SetTextAsync("Description", "Capacitor");
        await SetNumberAsync("Quantity", 5);
    }
}
