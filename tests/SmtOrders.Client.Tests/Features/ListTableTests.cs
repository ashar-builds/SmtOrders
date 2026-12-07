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

    [TestMethod]
    public void Tables_ShowFiveRowsPerPage()
    {
        var cut = RenderWith<ComponentsPage>("/api/components", Component);

        Assert.HasCount(5, cut.FindAll("table tbody tr"));
    }
}
