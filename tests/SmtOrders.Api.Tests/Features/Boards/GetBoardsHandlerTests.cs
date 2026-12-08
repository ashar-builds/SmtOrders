using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using SmtOrders.Api.Domain;
using SmtOrders.Api.Features.Boards;
using SmtOrders.Api.Tests.Support;

namespace SmtOrders.Api.Tests.Features.Boards;

[TestClass]
public sealed class GetBoardsHandlerTests(TestContext testContext)
{
    private readonly IBoardRepository repository = Substitute.For<IBoardRepository>();

    private CancellationToken CancellationToken => testContext.CancellationToken;

    [TestMethod]
    public async Task HandleAsync_WithoutFilter_ReturnsAllBoardsWithComponentsInRepositoryOrder()
    {
        var first = TestData.NewBoard("First", TestData.NewComponent());
        var second = TestData.NewBoard("Second");
        repository.GetAllDetailsAsync(null, CancellationToken).Returns(new List<Board> { first, second });

        var result = await new GetBoardsHandler(repository, NullLogger<GetBoardsHandler>.Instance).HandleAsync(null, CancellationToken);

        var responses = ResultAssert.Succeeded(result);
        Assert.HasCount(2, responses);
        Assert.AreEqual("First", responses[0].Description);
        Assert.AreEqual("Second", responses[1].Description);
        Assert.ContainsSingle(responses[0].Components);
        Assert.IsEmpty(responses[1].Components);
    }

    [TestMethod]
    public async Task HandleAsync_WithOrderFilter_PassesTheOrderIdToTheRepository()
    {
        var orderId = Guid.CreateVersion7();
        repository.GetAllDetailsAsync(orderId, CancellationToken).Returns(new List<Board> { TestData.NewBoard() });

        var result = await new GetBoardsHandler(repository, NullLogger<GetBoardsHandler>.Instance).HandleAsync(orderId, CancellationToken);

        Assert.ContainsSingle(ResultAssert.Succeeded(result));
        await repository.Received(1).GetAllDetailsAsync(orderId, CancellationToken);
    }

    [TestMethod]
    public async Task HandleAsync_NoBoards_ReturnsEmptyList()
    {
        repository.GetAllDetailsAsync(Arg.Any<Guid?>(), CancellationToken).Returns(new List<Board>());

        var result = await new GetBoardsHandler(repository, NullLogger<GetBoardsHandler>.Instance).HandleAsync(null, CancellationToken);

        Assert.IsEmpty(ResultAssert.Succeeded(result));
    }
}
