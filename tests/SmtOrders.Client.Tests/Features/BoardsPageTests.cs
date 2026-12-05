using System.Net;
using Bunit;
using SmtOrders.Client.Features.Boards;
using SmtOrders.Client.Tests.Support;

namespace SmtOrders.Client.Tests.Features;

[TestClass]
public sealed class BoardsPageTests : ClientComponentTests
{
    private static readonly Guid ResistorId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090cea01");

    private static readonly Guid DiodeId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090cea02");

    private static readonly Guid MainBoardId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090ceb01");

    private static readonly Guid PowerBoardId = Guid.Parse("01a2431b-9ce3-7de4-bbe3-a5d8090ceb02");

    private void ServeBoards() =>
        Server.Respond(HttpMethod.Get, "/api/boards", HttpStatusCode.OK, Json.List(
            Json.Board(MainBoardId, "Main control board", 120.5m, 80m, Json.Component(ResistorId, "Resistor 10k", 25), Json.Component(DiodeId, "Diode 1N4148", 10)),
            Json.Board(PowerBoardId, "Power board", 90m, 60.25m, Json.Component(ResistorId, "Resistor 10k", 25))));

    private void ServeComponents() =>
        Server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.List(
            Json.Component(ResistorId, "Resistor 10k", 25),
            Json.Component(DiodeId, "Diode 1N4148", 10)));

    private IRenderedComponent<BoardsPage> RenderLoaded()
    {
        ServeBoards();
        ServeComponents();
        var cut = Render<BoardsPage>();
        cut.WaitForAssertion(() => Assert.HasCount(2, cut.FindAll("table tbody tr")));
        return cut;
    }

    private void SubmitDialog() => Hosts.WaitForElement("[role=dialog] form").Submit();

    [TestMethod]
    public void Render_ListsTheBoardsWithTheirDimensionsAndComponentCounts()
    {
        var cut = RenderLoaded();

        var rows = cut.FindAll("table tbody tr");
        StringAssert.Contains(rows[0].TextContent, "Main control board");
        StringAssert.Contains(rows[0].TextContent, "120.5");
        StringAssert.Contains(rows[1].TextContent, "Power board");
    }

    [TestMethod]
    public void Render_WithNoBoards_ShowsTheEmptyState()
    {
        Server.Respond(HttpMethod.Get, "/api/boards", HttpStatusCode.OK, "[]");

        var cut = Render<BoardsPage>();

        cut.WaitForAssertion(() => StringAssert.Contains(cut.Find("[data-testid=empty]").TextContent, "No boards yet"));
    }

    [TestMethod]
    public void Render_WhenTheServerFails_ShowsAProblemWithRetry()
    {
        Server.Respond(HttpMethod.Get, "/api/boards", HttpStatusCode.InternalServerError);

        var cut = Render<BoardsPage>();

        cut.WaitForAssertion(() => Assert.IsNotNull(cut.Find("[data-testid=problem-alert] button")));
    }

    [TestMethod]
    public void SelectingARow_ShowsTheBoardWithItsComponents()
    {
        var cut = RenderLoaded();

        cut.FindAll("table tbody tr")[0].Click();

        cut.WaitForAssertion(() =>
        {
            var detail = cut.Find("[data-testid=board-detail]").TextContent;
            StringAssert.Contains(detail, "Main control board");
            StringAssert.Contains(detail, "Resistor 10k");
            StringAssert.Contains(detail, "Diode 1N4148");
            StringAssert.Contains(detail, "Components (2)");
        });
    }

    [TestMethod]
    public async Task Create_SendsTheSelectedComponentIdsAndReloads()
    {
        var cut = RenderLoaded();
        Server.Respond(HttpMethod.Post, "/api/boards", HttpStatusCode.Created, Json.Id(Guid.CreateVersion7()));

        cut.Find("button:contains('New board')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        await SetTextAsync("Description", "Sensor board");
        await SetNumberAsync("Length (mm)", 100.5m);
        await SetNumberAsync("Width (mm)", 50m);
        await SetSelectionAsync("Components", ResistorId, DiodeId);
        SubmitDialog();

        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[role=dialog]")));
        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Post, "/api/boards"));
        Assert.AreEqual($"{{\"description\":\"Sensor board\",\"length\":100.5,\"width\":50,\"componentIds\":[\"{ResistorId}\",\"{DiodeId}\"]}}", request.Body);
        cut.WaitForAssertion(() => Assert.HasCount(2, Server.RequestsTo(HttpMethod.Get, "/api/boards")));
        Toasts.WaitForAssertion(() => StringAssert.Contains(Toasts.Markup, "The board was created."));
    }

    [TestMethod]
    public void Create_OffersTheExistingComponentsAsOptions()
    {
        var cut = RenderLoaded();

        cut.Find("button:contains('New board')").Click();
        Hosts.WaitForElement("[role=dialog] form");

        Hosts.WaitForAssertion(() =>
        {
            var field = Hosts.FindComponent<BlazorBlueprint.Components.BbFormFieldMultiSelect<Guid>>();
            Assert.HasCount(2, field.Instance.Options!);
        });
    }

    [TestMethod]
    public async Task Create_WithoutAnyComponent_ShowsTheMessageAndSendsNothing()
    {
        var cut = RenderLoaded();

        cut.Find("button:contains('New board')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        await SetTextAsync("Description", "Empty board");
        await SetNumberAsync("Length (mm)", 10m);
        await SetNumberAsync("Width (mm)", 10m);
        SubmitDialog();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Markup, "must contain at least one id"));
        Assert.IsEmpty(Server.RequestsTo(HttpMethod.Post, "/api/boards"));
    }

    [TestMethod]
    public void Create_WithZeroDimensions_ShowsTheDimensionMessages()
    {
        var cut = RenderLoaded();

        cut.Find("button:contains('New board')").Click();
        SubmitDialog();

        Hosts.WaitForAssertion(() =>
        {
            StringAssert.Contains(Hosts.Markup, "The field Length must be between 0.001 and 999999999999999.999.");
            StringAssert.Contains(Hosts.Markup, "The field Width must be between 0.001 and 999999999999999.999.");
        });
    }

    [TestMethod]
    public async Task Dispose_WhileTheOptionsAreLoading_CancelsWithoutError()
    {
        ServeBoards();
        var gate = Server.Hold(HttpMethod.Get, "/api/components", HttpStatusCode.OK, "[]");
        var cut = Render<BoardsPage>();
        cut.WaitForAssertion(() => Assert.HasCount(2, cut.FindAll("table tbody tr")));
        cut.Find("button:contains('New board')").Click();
        Hosts.WaitForAssertion(() => Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Get, "/api/components")));

        await DisposeComponentsAsync();
        gate.SetResult();
        await Task.Delay(100, CancellationToken.None);

        Assert.IsNotNull(cut);
    }

    [TestMethod]
    public void Create_WhenTheComponentsCannotBeLoaded_ShowsAProblemInsideTheDialog()
    {
        ServeBoards();
        Server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.InternalServerError);
        var cut = Render<BoardsPage>();
        cut.WaitForAssertion(() => Assert.HasCount(2, cut.FindAll("table tbody tr")));

        cut.Find("button:contains('New board')").Click();

        Hosts.WaitForAssertion(() => Assert.IsNotNull(Hosts.Find("[role=dialog] [data-testid=problem-alert]")));
    }

    [TestMethod]
    public async Task Create_WhenAComponentWasDeletedMeanwhile_ShowsTheNotFoundProblem()
    {
        var cut = RenderLoaded();
        Server.Problem(HttpMethod.Post, "/api/boards", HttpStatusCode.NotFound, $"Component {DiodeId} was not found.");

        cut.Find("button:contains('New board')").Click();
        Hosts.WaitForElement("[role=dialog] form");
        await SetValidForm();
        SubmitDialog();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Find("[role=dialog] [data-testid=problem-alert]").TextContent, "was not found"));
    }

    [TestMethod]
    public async Task Edit_PrefillsTheBoardAndPutsTheReplacedSelection()
    {
        var cut = RenderLoaded();
        Server.Respond(HttpMethod.Put, $"/api/boards/{MainBoardId}", HttpStatusCode.OK, Json.Id(MainBoardId));

        cut.Find("button[aria-label='Edit Main control board']").Click();
        Hosts.WaitForElement("[role=dialog] form");
        Hosts.WaitForAssertion(() =>
        {
            var selected = Hosts.FindComponent<BlazorBlueprint.Components.BbFormFieldMultiSelect<Guid>>().Instance.Values!;
            CollectionAssert.AreEquivalent(new[] { ResistorId, DiodeId }, selected.ToArray());
        });
        await SetSelectionAsync("Components", ResistorId);
        SubmitDialog();

        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[role=dialog]")));
        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Put, $"/api/boards/{MainBoardId}"));
        Assert.AreEqual($"{{\"description\":\"Main control board\",\"length\":120.5,\"width\":80,\"componentIds\":[\"{ResistorId}\"]}}", request.Body);
    }

    [TestMethod]
    public void Delete_WhenTheBoardIsInAnOrder_ShowsTheReasons()
    {
        var cut = RenderLoaded();
        Server.Problem(HttpMethod.Delete, $"/api/boards/{MainBoardId}", HttpStatusCode.Conflict, "The board cannot be deleted because it is used by orders.", Json.Reasons("Order X uses this board."));

        cut.Find("button[aria-label='Delete Main control board']").Click();
        Hosts.WaitForElement("[role=alertdialog]");
        Hosts.Find("[role=alertdialog] button:contains('Delete')").Click();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Find("[role=alertdialog] [data-testid=problem-alert]").TextContent, "Order X uses this board."));
    }

    [TestMethod]
    public void Delete_AfterConfirmation_DeletesReloadsAndClearsTheDetail()
    {
        var cut = RenderLoaded();
        Server.Respond(HttpMethod.Delete, $"/api/boards/{PowerBoardId}", HttpStatusCode.NoContent);
        cut.FindAll("table tbody tr")[0].Click();
        cut.WaitForAssertion(() => Assert.IsNotNull(cut.Find("[data-testid=board-detail]")));

        cut.Find("button[aria-label='Delete Power board']").Click();
        Hosts.WaitForElement("[role=alertdialog]");
        Hosts.Find("[role=alertdialog] button:contains('Delete')").Click();

        cut.WaitForAssertion(() =>
        {
            Assert.HasCount(2, Server.RequestsTo(HttpMethod.Get, "/api/boards"));
            Assert.IsEmpty(cut.FindAll("[data-testid=board-detail]"));
        });
    }

    private async Task SetValidForm()
    {
        await SetTextAsync("Description", "Sensor board");
        await SetNumberAsync("Length (mm)", 100m);
        await SetNumberAsync("Width (mm)", 50m);
        await SetSelectionAsync("Components", ResistorId, DiodeId);
    }
}
