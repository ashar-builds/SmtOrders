using Microsoft.AspNetCore.Mvc;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Controllers;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Api.Features.Boards;

/// <summary>Manages boards and, through them, the components mounted on them.</summary>
[Route("api/boards")]
public sealed class BoardsController : ApiControllerBase
{
    /// <summary>Gets all boards with their components, optionally only the boards used by one order.</summary>
    /// <param name="orderId">When given, only boards used by this order are returned.</param>
    [HttpGet]
    [ValidationProblemResponse]
    [ProducesResponseType<IReadOnlyList<BoardResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<BoardResponse>>> GetAll(
        [FromQuery, NotEmptyGuid] Guid? orderId,
        [FromServices] GetBoardsHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(orderId, cancellationToken));

    /// <summary>Gets a board with its components.</summary>
    /// <param name="id">The identifier of the board.</param>
    [HttpGet("{id:guid}")]
    [ValidationProblemResponse]
    [ProducesResponseType<BoardResponse>(StatusCodes.Status200OK)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BoardResponse>> GetById(
        [NotEmptyGuid] Guid id,
        [FromServices] GetBoardByIdHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, cancellationToken));

    /// <summary>Creates a board from existing components.</summary>
    /// <param name="request">The data of the new board.</param>
    [HttpPost]
    [ProducesResponseType<IdResponse>(StatusCodes.Status201Created)]
    [ValidationProblemResponse]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdResponse>> Create(
        CreateBoardRequest request,
        [FromServices] CreateBoardHandler handler,
        CancellationToken cancellationToken) =>
        ToCreated(await handler.HandleAsync(request, cancellationToken), nameof(GetById), created => new { id = created.Id });

    /// <summary>Updates a board and replaces the components it uses.</summary>
    /// <param name="id">The identifier of the board.</param>
    /// <param name="request">The new data of the board.</param>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<IdResponse>(StatusCodes.Status200OK)]
    [ValidationProblemResponse]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdResponse>> Update(
        [NotEmptyGuid] Guid id,
        UpdateBoardRequest request,
        [FromServices] UpdateBoardHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, request, cancellationToken));

    /// <summary>Deletes a board that no order uses.</summary>
    /// <param name="id">The identifier of the board.</param>
    [HttpDelete("{id:guid}")]
    [ValidationProblemResponse]
    [NoContentResponse]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Delete(
        [NotEmptyGuid] Guid id,
        [FromServices] DeleteBoardHandler handler,
        CancellationToken cancellationToken) =>
        ToNoContent(await handler.HandleAsync(id, cancellationToken));
}
