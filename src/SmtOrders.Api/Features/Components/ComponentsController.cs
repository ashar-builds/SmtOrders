using Microsoft.AspNetCore.Mvc;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Controllers;

namespace SmtOrders.Api.Features.Components;

/// <summary>Manages the components mounted on boards.</summary>
[Route("api/components")]
public sealed class ComponentsController : ApiControllerBase
{
    /// <summary>Gets all components, optionally only those of one board.</summary>
    /// <param name="boardId">When given, only components of this board are returned.</param>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ComponentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ComponentResponse>>> GetAll(
        [FromQuery] Guid? boardId,
        [FromServices] GetComponentsHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(boardId, cancellationToken));

    /// <summary>Gets a component.</summary>
    /// <param name="id">The identifier of the component.</param>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ComponentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComponentResponse>> GetById(
        Guid id,
        [FromServices] GetComponentByIdHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, cancellationToken));

    /// <summary>Creates a component for an existing board.</summary>
    /// <param name="request">The data of the new component.</param>
    [HttpPost]
    [ProducesResponseType<IdResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdResponse>> Create(
        CreateComponentRequest request,
        [FromServices] CreateComponentHandler handler,
        CancellationToken cancellationToken) =>
        ToCreated(await handler.HandleAsync(request, cancellationToken), nameof(GetById), created => new { id = created.Id });

    /// <summary>Updates a component.</summary>
    /// <param name="id">The identifier of the component.</param>
    /// <param name="request">The new data of the component.</param>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<IdResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdResponse>> Update(
        Guid id,
        UpdateComponentRequest request,
        [FromServices] UpdateComponentHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, request, cancellationToken));

    /// <summary>Deletes a component.</summary>
    /// <param name="id">The identifier of the component.</param>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(
        Guid id,
        [FromServices] DeleteComponentHandler handler,
        CancellationToken cancellationToken) =>
        ToNoContent(await handler.HandleAsync(id, cancellationToken));
}
