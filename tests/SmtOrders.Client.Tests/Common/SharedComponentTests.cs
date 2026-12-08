using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using SmtOrders.Client.Common.Components;
using SmtOrders.Client.Common.Handlers;
using SmtOrders.Client.Common.Layout;
using SmtOrders.Client.Common.Results;
using SmtOrders.Client.Tests.Support;
using SmtOrders.Contracts.Results;

namespace SmtOrders.Client.Tests.Common;

[TestClass]
public sealed class SharedComponentTests : ClientComponentTests
{
    [TestMethod]
    public void ProblemAlert_WithoutAnError_RendersNothing()
    {
        var cut = Render<ProblemAlert>();

        Assert.IsEmpty(cut.FindAll("[data-testid=problem-alert]"));
    }

    [TestMethod]
    public void ProblemAlert_ConflictError_ShowsTheTitleAndEveryReason()
    {
        var cut = Render<ProblemAlert>(parameters => parameters.Add(p => p.Error, new ConflictError("In use.", ["Board A", "Board B"])));

        var text = cut.Find("[data-testid=problem-alert]").TextContent;
        StringAssert.Contains(text, "In use.");
        Assert.HasCount(2, cut.FindAll("li"));
    }

    [TestMethod]
    public void ProblemAlert_ValidationError_ShowsTheReasons()
    {
        var cut = Render<ProblemAlert>(parameters => parameters.Add(p => p.Error, new ValidationError("Invalid.", ["Reason one."])));

        StringAssert.Contains(cut.Find("li").TextContent, "Reason one.");
    }

    [TestMethod]
    public void ProblemAlert_FieldValidationError_PointsAtTheHighlightedFields()
    {
        var error = new FieldValidationError("One or more validation errors occurred.", new Dictionary<string, string[]> { ["A"] = ["b"] });

        var cut = Render<ProblemAlert>(parameters => parameters.Add(p => p.Error, error));

        var text = cut.Find("[data-testid=problem-alert]").TextContent;
        StringAssert.Contains(text, "Check the highlighted fields.");
        Assert.DoesNotContain("One or more validation errors", text);
    }

    [TestMethod]
    [DataRow("notfound")]
    [DataRow("unavailable")]
    [DataRow("unexpected")]
    public void ProblemAlert_OtherErrors_ShowOnlyTheTitle(string kind)
    {
        ResultError error = kind switch
        {
            "notfound" => new NotFoundError("Missing."),
            "unavailable" => new UnavailableError("Down."),
            _ => new UnexpectedError("Broken."),
        };

        var cut = Render<ProblemAlert>(parameters => parameters.Add(p => p.Error, error));

        StringAssert.Contains(cut.Find("[data-testid=problem-alert]").TextContent, error.Title);
        Assert.IsEmpty(cut.FindAll("li"));
    }

    [TestMethod]
    public void ProblemAlert_WithoutARetryCallback_HasNoRetryButton()
    {
        var cut = Render<ProblemAlert>(parameters => parameters.Add(p => p.Error, new UnexpectedError("Broken.")));

        Assert.IsEmpty(cut.FindAll("button"));
    }

    [TestMethod]
    public void ProblemAlert_WithARetryCallback_InvokesItWhenTheButtonIsClicked()
    {
        var retried = 0;
        var cut = Render<ProblemAlert>(parameters => parameters
            .Add(p => p.Error, new UnexpectedError("Broken."))
            .Add(p => p.OnRetry, EventCallback.Factory.Create(this, () => retried++)));

        cut.Find("button").Click();

        Assert.AreEqual(1, retried);
    }

    [TestMethod]
    public void AsyncListView_WhileLoading_ShowsOnlyTheLoadingState()
    {
        var cut = Render<AsyncListView<string>>(parameters => parameters
            .Add(p => p.Items, ["a"])
            .Add(p => p.Loading, true)
            .Add(p => p.ChildContent, items => $"<p>{items.Count}</p>"));

        Assert.IsNotNull(cut.Find("[data-testid=loading]"));
        Assert.IsEmpty(cut.FindAll("p"));
    }

    [TestMethod]
    public void AsyncListView_WithAnError_ShowsTheProblem()
    {
        var cut = Render<AsyncListView<string>>(parameters => parameters
            .Add(p => p.Items, [])
            .Add(p => p.Error, new UnexpectedError("Broken."))
            .Add(p => p.ChildContent, items => $"<p>{items.Count}</p>"));

        StringAssert.Contains(cut.Find("[data-testid=problem-alert]").TextContent, "Broken.");
    }

    [TestMethod]
    public void AsyncListView_WithNoItems_ShowsTheEmptyState()
    {
        var cut = Render<AsyncListView<string>>(parameters => parameters
            .Add(p => p.Items, [])
            .Add(p => p.EmptyTitle, "Nothing")
            .Add(p => p.EmptyDescription, "Add something.")
            .Add(p => p.ChildContent, items => $"<p>{items.Count}</p>"));

        var text = cut.Find("[data-testid=empty]").TextContent;
        StringAssert.Contains(text, "Nothing");
        StringAssert.Contains(text, "Add something.");
    }

    [TestMethod]
    public void AsyncListView_WithItems_RendersTheChildContentWithThem()
    {
        var cut = Render<AsyncListView<string>>(parameters => parameters
            .Add(p => p.Items, ["a", "b"])
            .Add(p => p.ChildContent, items => $"<p>{items.Count} items</p>"));

        Assert.AreEqual("2 items", cut.Find("p").TextContent);
    }

    [TestMethod]
    public void ConfirmDeleteDialog_Confirm_RunsTheActionWithTheTokenClosesAndNotifies()
    {
        CancellationToken? received = null;
        var deleted = 0;
        bool? open = true;
        var cut = Render<ConfirmDeleteDialog>(parameters => parameters
            .Add(p => p.Open, true)
            .Add(p => p.Title, "Delete it?")
            .Add(p => p.OpenChanged, EventCallback.Factory.Create<bool>(this, value => open = value))
            .Add(p => p.Deleted, EventCallback.Factory.Create(this, () => deleted++))
            .Add(p => p.OnConfirm, token =>
            {
                received = token;
                return Task.FromResult<Result<Unit>>(Unit.Value);
            }));

        Hosts.WaitForElement("[role=alertdialog] button:contains('Delete')").Click();

        cut.WaitForAssertion(() => Assert.AreEqual(1, deleted));
        Assert.IsFalse(open);
        Assert.IsNotNull(received);
        Assert.IsTrue(received.Value.CanBeCanceled);
    }

    [TestMethod]
    public void ConfirmDeleteDialog_WhenTheActionFails_ShowsTheProblemAndStaysOpen()
    {
        var deleted = 0;
        var closed = false;
        var cut = Render<ConfirmDeleteDialog>(parameters => parameters
            .Add(p => p.Open, true)
            .Add(p => p.Title, "Delete it?")
            .Add(p => p.OpenChanged, EventCallback.Factory.Create<bool>(this, _ => closed = true))
            .Add(p => p.Deleted, EventCallback.Factory.Create(this, () => deleted++))
            .Add(p => p.OnConfirm, _ => Task.FromResult<Result<Unit>>(new ConflictError("In use.", ["Board A"]))));

        Hosts.WaitForElement("[role=alertdialog] button:contains('Delete')").Click();

        Hosts.WaitForAssertion(() => StringAssert.Contains(Hosts.Find("[data-testid=problem-alert]").TextContent, "Board A"));
        Assert.AreEqual(0, deleted);
        Assert.IsFalse(closed);
        Assert.IsNotNull(cut);
    }

    [TestMethod]
    public void ConfirmDeleteDialog_WhenOpenedAgain_ForgetsThePreviousProblem()
    {
        var cut = Render<ConfirmDeleteDialog>(parameters => parameters
            .Add(p => p.Open, true)
            .Add(p => p.Title, "Delete it?")
            .Add(p => p.OpenChanged, EventCallback.Factory.Create<bool>(this, _ => { }))
            .Add(p => p.OnConfirm, _ => Task.FromResult<Result<Unit>>(new UnexpectedError("Broken."))));
        Hosts.WaitForElement("[role=alertdialog] button:contains('Delete')").Click();
        Hosts.WaitForAssertion(() => Assert.IsNotNull(Hosts.Find("[data-testid=problem-alert]")));

        cut.Render(parameters => parameters.Add(p => p.Open, false));
        cut.Render(parameters => parameters.Add(p => p.Open, true));

        Hosts.WaitForAssertion(() => Assert.IsEmpty(Hosts.FindAll("[data-testid=problem-alert]")));
    }

    [TestMethod]
    public async Task ConfirmDeleteDialog_WhenDisposedWhileDeleting_CancelsWithoutError()
    {
        var started = new TaskCompletionSource();
        var cut = Render<ConfirmDeleteDialog>(parameters => parameters
            .Add(p => p.Open, true)
            .Add(p => p.Title, "Delete it?")
            .Add(p => p.OpenChanged, EventCallback.Factory.Create<bool>(this, _ => { }))
            .Add(p => p.OnConfirm, async token =>
            {
                started.SetResult();
                await Task.Delay(Timeout.Infinite, token);
                return Unit.Value;
            }));
        Hosts.WaitForElement("[role=alertdialog] button:contains('Delete')").Click();
        await started.Task;

        await DisposeComponentsAsync();
        await Task.Delay(100, CancellationToken.None);

        Assert.IsNotNull(cut);
    }

    [TestMethod]
    public void MainLayout_RendersTheNavigationAndTheBody()
    {
        var cut = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => builder.AddMarkupContent(0, "<p id=\"body\">Hello</p>"))));

        Assert.AreEqual("Hello", cut.Find("#body").TextContent);
        var links = cut.FindAll("a").Select(link => link.GetAttribute("href")).ToList();
        CollectionAssert.IsSubsetOf(new[] { "/orders", "/boards", "/components" }, links);
    }

    [TestMethod]
    public void MainLayout_TheLogoLinksToTheHomePage()
    {
        var cut = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => { })));

        var logo = cut.Find("a[aria-label='SMT Orders home']");
        Assert.AreEqual("/", logo.GetAttribute("href"));
        StringAssert.Contains(logo.TextContent, "SMT Orders");
    }

    [TestMethod]
    public void MainLayout_NamesEveryMenuIconWhenTheSidebarIsCollapsed()
    {
        var cut = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => { })));

        var tooltips = cut.FindComponents<BlazorBlueprint.Components.BbSidebarMenuButton>().Select(button => button.Instance.Tooltip).ToArray();
        CollectionAssert.AreEqual(new[] { "Orders", "Boards", "Components" }, tooltips);
    }

    [TestMethod]
    public async Task MainLayout_ClosesTheMobileDrawerAfterNavigating()
    {
        var cut = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => { })));
        var provider = cut.FindComponent<BlazorBlueprint.Components.BbSidebarProvider>();
        await cut.InvokeAsync(() => provider.Instance.OpenMobileChanged.InvokeAsync(true));
        cut.WaitForAssertion(() => Assert.IsTrue(provider.Instance.OpenMobile));

        await cut.InvokeAsync(() => Services.GetRequiredService<NavigationManager>().NavigateTo("boards"));

        cut.WaitForAssertion(() => Assert.IsFalse(provider.Instance.OpenMobile));
    }

    [TestMethod]
    public void MainLayout_InitializesTheTheme()
    {
        Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => { })));

        Assert.IsTrue(JSInterop.Invocations.Any(invocation => invocation.Identifier.Contains("theme", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public void IndexPage_RedirectsToTheOrders()
    {
        Render<SmtOrders.Client.Pages.Index>();

        StringAssert.EndsWith(Services.GetRequiredService<NavigationManager>().Uri, "/orders");
    }

    [TestMethod]
    public void NotFoundPage_ExplainsThatThePageDoesNotExist()
    {
        var cut = Render<SmtOrders.Client.Pages.NotFound>();

        StringAssert.Contains(cut.Markup, "Page not found");
    }

    [TestMethod]
    public void ResultLogging_Success_ReturnsTheSameResultAndOnlyLogsAtDebugLevel()
    {
        var logger = new FakeLogger<SharedComponentTests>();
        Result<int> result = 5;

        var returned = result.Logged(logger, "Counting");

        Assert.AreEqual(5, returned.Match(value => value, _ => -1));
        Assert.AreEqual(LogLevel.Debug, Assert.ContainsSingle(logger.Collector.GetSnapshot()).Level);
    }

    [TestMethod]
    public void ResultLogging_Failure_ReturnsTheSameResultAndLogsOneWarningWithTheErrorType()
    {
        var logger = new FakeLogger<SharedComponentTests>();
        Result<int> result = new NotFoundError("Gone.");

        var returned = result.Logged(logger, "Counting");

        Assert.IsInstanceOfType<NotFoundError>(returned.Value);
        var record = Assert.ContainsSingle(logger.Collector.GetSnapshot());
        Assert.AreEqual(LogLevel.Warning, record.Level);
        StringAssert.Contains(record.Message, "Counting failed with NotFoundError: Gone.");
    }
}
