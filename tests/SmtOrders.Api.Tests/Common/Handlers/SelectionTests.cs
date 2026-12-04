using SmtOrders.Api.Common.Handlers;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Common.Handlers;

[TestClass]
public sealed class SelectionTests
{
    [TestMethod]
    public void Missing_EveryRequestedIdFound_ReturnsNothing()
    {
        var first = TestData.NewComponent();
        var second = TestData.NewComponent();

        var missing = Selection.Missing([first.Id, second.Id], [second, first]);

        Assert.IsEmpty(missing);
    }

    [TestMethod]
    public void Missing_SomeRequestedIdsNotFound_ReturnsOnlyThemInRequestOrder()
    {
        var found = TestData.NewComponent();
        var firstUnknown = Guid.CreateVersion7();
        var secondUnknown = Guid.CreateVersion7();

        var missing = Selection.Missing([firstUnknown, found.Id, secondUnknown], [found]);

        CollectionAssert.AreEqual(new[] { firstUnknown, secondUnknown }, missing.ToArray());
    }

    [TestMethod]
    public void Missing_NothingFound_ReturnsEveryRequestedId()
    {
        var requested = new[] { Guid.CreateVersion7(), Guid.CreateVersion7() };

        var missing = Selection.Missing(requested, []);

        CollectionAssert.AreEqual(requested, missing.ToArray());
    }
}
