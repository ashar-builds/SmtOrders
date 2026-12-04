using Microsoft.AspNetCore.Mvc;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Controllers;

namespace SmtOrders.Api.Features.Boards;

/// <summary>Manages boards and, through them, the components mounted on them.</summary>
[Route("api/boards")]
public sealed class BoardsController : ApiControllerBase
{
    /// <summary>Gets all boards with their components, optionally only those of one order.</summary>
    /// <param name="orderId">When given, only boards of this order are returned.</param>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<BoardResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BoardResponse>>> GetAll(
        [FromQuery] Guid? orderId,
        [FromServices] GetBoardsHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(orderId, cancellationToken));

    /// <summary>Gets a board with its components.</summary>
    /// <param name="id">The identifier of the board.</param>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<BoardResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardResponse>> GetById(
        Guid id,
        [FromServices] GetBoardByIdHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, cancellationToken));

    /// <summary>Creates a board for an existing order.</summary>
    /// <param name="request">The data of the new board.</param>
    [HttpPost]
    [ProducesResponseType<IdResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdResponse>> Create(
        CreateBoardRequest request,
        [FromServices] CreateBoardHandler handler,
        CancellationToken cancellationToken) =>
        ToCreated(await handler.HandleAsync(request, cancellationToken), nameof(GetById), created => new { id = created.Id });

    /// <summary>Updates a board.</summary>
    /// <param name="id">The identifier of the board.</param>
    /// <param name="request">The new data of the board.</param>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<IdResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdResponse>> Update(
        Guid id,
        UpdateBoardRequest request,
        [FromServices] UpdateBoardHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, request, cancellationToken));

    /// <summary>Deletes a board that has no components.</summary>
    /// <param name="id">The identifier of the board.</param>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Delete(
        Guid id,
        [FromServices] DeleteBoardHandler handler,
        CancellationToken cancellationToken) =>
        ToNoContent(await handler.HandleAsync(id, cancellationToken));
}
