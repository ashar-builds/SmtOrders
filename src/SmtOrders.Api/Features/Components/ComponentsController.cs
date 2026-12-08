using Microsoft.AspNetCore.Mvc;
using SmtOrders.Api.Common.Controllers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Api.Features.Components;

/// <summary>Manages the components mounted on boards.</summary>
[Route("api/components")]
public sealed class ComponentsController : ApiControllerBase
{
    /// <summary>Gets one page of components.</summary>
    /// <param name="query">The page, search, sort order and filters.</param>
    [HttpGet]
    [ValidationProblemResponse]
    [ProducesResponseType<PagedResponse<ComponentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ComponentResponse>>> GetAll(
        [FromQuery] ComponentQuery query,
        [FromServices] GetComponentsHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(query, cancellationToken));

    /// <summary>Gets a component.</summary>
    /// <param name="id">The identifier of the component.</param>
    [HttpGet("{id:guid}")]
    [ValidationProblemResponse]
    [ProducesResponseType<ComponentResponse>(StatusCodes.Status200OK)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ComponentResponse>> GetById(
        [NotEmptyGuid] Guid id,
        [FromServices] GetComponentByIdHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, cancellationToken));

    /// <summary>Creates a component. It needs no board; boards select it afterwards.</summary>
    /// <param name="request">The data of the new component.</param>
    [HttpPost]
    [ProducesResponseType<IdResponse>(StatusCodes.Status201Created)]
    [ValidationProblemResponse]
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
    [ValidationProblemResponse]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdResponse>> Update(
        [NotEmptyGuid] Guid id,
        UpdateComponentRequest request,
        [FromServices] UpdateComponentHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, request, cancellationToken));

    /// <summary>Deletes a component that no board uses.</summary>
    /// <param name="id">The identifier of the component.</param>
    [HttpDelete("{id:guid}")]
    [ValidationProblemResponse]
    [NoContentResponse]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    [ProblemResponse(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Delete(
        [NotEmptyGuid] Guid id,
        [FromServices] DeleteComponentHandler handler,
        CancellationToken cancellationToken) =>
        ToNoContent(await handler.HandleAsync(id, cancellationToken));
}
