using System.Text.Json;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using SmtOrders.Client.Common.Auth;
using SmtOrders.Client.Tests.Support;

namespace SmtOrders.Client.Tests.Common;

[TestClass]
public sealed class AccountMenuTests : ClientComponentTests
{
    private string ReturnPathAfterLoggingInFrom(string path)
    {
        Authorization.SetNotAuthorized();
        var navigation = (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(path);

        Render<AccountMenu>().Find("button").Click();

        var login = navigation.History.First();
        Assert.AreEqual("authentication/login", login.Uri);
        using var state = JsonDocument.Parse(login.Options.HistoryEntryState!);
        return new Uri(state.RootElement.GetProperty("returnUrl").GetString()!).PathAndQuery;
    }

    [TestMethod]
    [DataRow("authentication/logged-out")]
    [DataRow("authentication/login-failed")]
    [DataRow("authentication/logout-failed")]
    public void LoggingInFromASignInPage_ReturnsToTheOrders(string path) =>
        Assert.AreEqual("/orders", ReturnPathAfterLoggingInFrom(path));

    [TestMethod]
    [DataRow("boards")]
    [DataRow("components")]
    public void LoggingInFromAnyOtherPage_ReturnsToThatPage(string path) =>
        Assert.AreEqual($"/{path}", ReturnPathAfterLoggingInFrom(path));
}
