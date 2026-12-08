using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Domain;

[TestClass]
public sealed class EntitySelectionTests
{
    [TestMethod]
    public void ChangeBoards_RemovesTheNamedAndAddsTheNew()
    {
        var kept = TestData.NewBoard("Kept");
        var removed = TestData.NewBoard("Removed");
        var added = TestData.NewBoard("Added");
        var order = TestData.NewOrder("Order", kept, removed);

        order.ChangeBoards([added], [removed.Id]);

        CollectionAssert.AreEquivalent(new[] { kept, added }, order.Boards.ToArray());
    }

    [TestMethod]
    public void ChangeBoards_AddingOneAlreadyThereOrRemovingOneThatIsNot_ChangesNothing()
    {
        var board = TestData.NewBoard();
        var order = TestData.NewOrder("Order", board);

        order.ChangeBoards([board], [Guid.CreateVersion7()]);

        Assert.AreSame(board, Assert.ContainsSingle(order.Boards));
    }

    [TestMethod]
    public void ChangeComponents_RemovesTheNamedAndAddsTheNew()
    {
        var removed = TestData.NewComponent("Removed");
        var added = TestData.NewComponent("Added");
        var board = TestData.NewBoard("Board", removed);

        board.ChangeComponents([added], [removed.Id]);

        Assert.AreSame(added, Assert.ContainsSingle(board.Components));
    }
}
