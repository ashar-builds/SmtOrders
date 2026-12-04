using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Domain;

[TestClass]
public sealed class EntitySelectionTests
{
    [TestMethod]
    public void ReplaceBoards_OnOrderWithoutBoards_AddsEveryBoard()
    {
        var order = TestData.NewOrder();
        var first = TestData.NewBoard("First");
        var second = TestData.NewBoard("Second");

        order.ReplaceBoards([first, second]);

        CollectionAssert.AreEquivalent(new[] { first, second }, order.Boards.ToArray());
    }

    [TestMethod]
    public void ReplaceBoards_WithPartialOverlap_KeepsSharedAddsNewAndRemovesTheRest()
    {
        var kept = TestData.NewBoard("Kept");
        var removed = TestData.NewBoard("Removed");
        var added = TestData.NewBoard("Added");
        var order = TestData.NewOrder("Order", kept, removed);

        order.ReplaceBoards([kept, added]);

        CollectionAssert.AreEquivalent(new[] { kept, added }, order.Boards.ToArray());
        Assert.DoesNotContain(removed, order.Boards);
    }

    [TestMethod]
    public void ReplaceBoards_WithTheSameBoards_ChangesNothing()
    {
        var first = TestData.NewBoard("First");
        var second = TestData.NewBoard("Second");
        var order = TestData.NewOrder("Order", first, second);

        order.ReplaceBoards([second, first]);

        CollectionAssert.AreEquivalent(new[] { first, second }, order.Boards.ToArray());
    }

    [TestMethod]
    public void ReplaceBoards_WithDifferentInstanceOfAKnownId_DoesNotDuplicateTheBoard()
    {
        var board = TestData.NewBoard("Board");
        var order = TestData.NewOrder("Order", board);
        var sameIdentity = new SmtOrders.Api.Domain.Board
        {
            Id = board.Id,
            Description = "Reloaded",
            Length = 1m,
            Width = 1m,
        };

        order.ReplaceBoards([sameIdentity]);

        Assert.AreSame(board, Assert.ContainsSingle(order.Boards));
    }

    [TestMethod]
    public void ReplaceBoards_WithNoBoards_RemovesAll()
    {
        var order = TestData.NewOrder("Order", TestData.NewBoard("First"), TestData.NewBoard("Second"));

        order.ReplaceBoards([]);

        Assert.IsEmpty(order.Boards);
    }

    [TestMethod]
    public void ReplaceComponents_OnBoardWithoutComponents_AddsEveryComponent()
    {
        var board = TestData.NewBoard();
        var first = TestData.NewComponent("First");
        var second = TestData.NewComponent("Second");

        board.ReplaceComponents([first, second]);

        CollectionAssert.AreEquivalent(new[] { first, second }, board.Components.ToArray());
    }

    [TestMethod]
    public void ReplaceComponents_WithPartialOverlap_KeepsSharedAddsNewAndRemovesTheRest()
    {
        var kept = TestData.NewComponent("Kept");
        var removed = TestData.NewComponent("Removed");
        var added = TestData.NewComponent("Added");
        var board = TestData.NewBoard("Board", kept, removed);

        board.ReplaceComponents([kept, added]);

        CollectionAssert.AreEquivalent(new[] { kept, added }, board.Components.ToArray());
        Assert.DoesNotContain(removed, board.Components);
    }

    [TestMethod]
    public void ReplaceComponents_WithNoComponents_RemovesAll()
    {
        var board = TestData.NewBoard("Board", TestData.NewComponent());

        board.ReplaceComponents([]);

        Assert.IsEmpty(board.Components);
    }
}
