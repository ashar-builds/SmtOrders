using System.Net;
using Bunit;
using SmtOrders.Client.Features.Boards;
using SmtOrders.Client.Features.Components;
using SmtOrders.Client.Features.Orders;
using SmtOrders.Client.Tests.Support;

namespace SmtOrders.Client.Tests.Features;

[TestClass]
public sealed class ListTableTests : ClientComponentTests
{
    private IRenderedComponent<TPage> RenderWith<TPage>(string path, Func<int, string> item)
        where TPage : Microsoft.AspNetCore.Components.IComponent
    {
        Server.Respond(HttpMethod.Get, path, HttpStatusCode.OK, Json.List(Enumerable.Range(1, 6).Select(item).ToArray()));
        var cut = Render<TPage>();
        cut.WaitForElement("table tbody tr");
        return cut;
    }

    private void AssertOnlyTheOptionalColumnsCanBeHidden<TPage>(IRenderedComponent<TPage> cut, params string[] optional)
        where TPage : Microsoft.AspNetCore.Components.IComponent
    {
        List<string> Headers() => cut.FindAll("table thead th").Select(header => header.TextContent.Trim()).ToList();
        CollectionAssert.AreEqual((string[])["Description", .. optional, "Actions"], Headers());

        cut.Find("button:contains('Columns')").Click();
        Hosts.WaitForAssertion(() => CollectionAssert.AreEqual(
            optional,
            Hosts.FindAll("[role=menuitemcheckbox]").Select(entry => entry.TextContent.Trim()).ToArray()));

        for (var index = 0; index < optional.Length; index++)
        {
            Hosts.FindAll("[role=menuitemcheckbox]")[index].Click();
        }

        cut.WaitForAssertion(() => CollectionAssert.AreEqual((string[])["Description", "Actions"], Headers()));
    }

    private static string Component(int number) => Json.Component(Guid.CreateVersion7(), $"Part {number}", number);

    private static string Board(int number) => Json.Board(Guid.CreateVersion7(), $"Board {number}", 10m, 5m);

    private static string Order(int number) => Json.Order(Guid.CreateVersion7(), $"Order {number}", "2026-12-04T08:00:00+00:00");

    [TestMethod]
    public void Components_KeepTheDescriptionAndActionsColumns() =>
        AssertOnlyTheOptionalColumnsCanBeHidden(RenderWith<ComponentsPage>("/api/components", Component), "Quantity");

    [TestMethod]
    public void Boards_KeepTheDescriptionAndActionsColumns() =>
        AssertOnlyTheOptionalColumnsCanBeHidden(RenderWith<BoardsPage>("/api/boards", Board), "Length (mm)", "Width (mm)", "Components");

    [TestMethod]
    public void Orders_KeepTheDescriptionAndActionsColumns() =>
        AssertOnlyTheOptionalColumnsCanBeHidden(RenderWith<OrdersPage>("/api/orders", Order), "Order date", "Boards");

    private void AssertTheDetailOpensInADialogAndCanBeReopened<TPage>(IRenderedComponent<TPage> cut, string testId)
        where TPage : Microsoft.AspNetCore.Components.IComponent
    {
        var detail = $"[role=dialog][data-testid={testId}]";

        for (var attempt = 0; attempt < 2; attempt++)
        {
            cut.Find("button[aria-label^='View ']").Click();
            Hosts.WaitForElement(detail);
            Assert.IsEmpty(cut.FindAll($"[data-testid={testId}]"));

            Hosts.FindAll($"{detail} button")[^1].Click();
            Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll(detail)));
        }
    }

    [TestMethod]
    public void Boards_ShowTheDetailInADialog() =>
        AssertTheDetailOpensInADialogAndCanBeReopened(RenderWith<BoardsPage>("/api/boards", Board), "board-detail");

    [TestMethod]
    public void Orders_ShowTheDetailInADialog() =>
        AssertTheDetailOpensInADialogAndCanBeReopened(RenderWith<OrdersPage>("/api/orders", Order), "order-detail");

    [TestMethod]
    public void ClickingARow_DoesNotOpenTheDetail()
    {
        var cut = RenderWith<OrdersPage>("/api/orders", Order);

        cut.Find("table tbody tr td").Click();
        Assert.IsEmpty(Hosts.FindAll("[data-testid=order-detail]"));
    }

    [TestMethod]
    public void Components_HaveNoViewAction()
    {
        var cut = RenderWith<ComponentsPage>("/api/components", Component);

        Assert.IsEmpty(cut.FindAll("button[aria-label^='View ']"));
    }

    private static bool IsNextPage(AngleSharp.Dom.IElement button) =>
        $"{button.GetAttribute("aria-label")} {button.TextContent}".Contains("next", StringComparison.OrdinalIgnoreCase);

    [TestMethod]
    public void APageLeftEmptyByADeletion_StepsBackToTheLastPage()
    {
        Server.Respond(HttpMethod.Get, "/api/components", HttpStatusCode.OK, Json.Page(6, Enumerable.Range(1, 5).Select(Component).ToArray()));
        Server.Respond(HttpMethod.Get, "/api/components?page=2&pageSize=5", HttpStatusCode.OK, Json.Page(5));
        var cut = Render<ComponentsPage>();
        cut.WaitForElement("table tbody tr");

        cut.WaitForAssertion(() => Assert.IsTrue(cut.FindAll("button").Any(IsNextPage)));
        cut.FindAll("button").First(IsNextPage).Click();

        cut.WaitForAssertion(() =>
        {
            Assert.HasCount(3, Server.RequestsTo(HttpMethod.Get, "/api/components"));
            StringAssert.Contains(Server.Requests[^1].PathAndQuery, "page=1&");
        });
    }

    [TestMethod]
    public void Tables_AskTheApiForFiveRowsAtATime()
    {
        var cut = RenderWith<ComponentsPage>("/api/components", Component);

        var request = Assert.ContainsSingle(Server.RequestsTo(HttpMethod.Get, "/api/components"));
        StringAssert.Contains(request.PathAndQuery, "page=1&pageSize=5");
    }
}
