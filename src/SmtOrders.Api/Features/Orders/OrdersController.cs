using Microsoft.AspNetCore.Mvc;
using SmtOrders.Api.Common.Controllers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Api.Features.Orders;

/// <summary>Manages orders and which boards they include.</summary>
[Route("api/orders")]
public sealed class OrdersController : ApiControllerBase
{
    /// <summary>Gets one page of orders.</summary>
    /// <param name="query">The page, search, sort order and filters.</param>
    [HttpGet]
    [ValidationProblemResponse]
    [ProducesResponseType<PagedResponse<OrderResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<OrderResponse>>> GetAll(
        [FromQuery] OrderQuery query,
        [FromServices] GetOrdersHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(query, cancellationToken));

    /// <summary>Gets an order.</summary>
    /// <param name="id">The identifier of the order.</param>
    [HttpGet("{id:guid}")]
    [ValidationProblemResponse]
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetById(
        [NotEmptyGuid] Guid id,
        [FromServices] GetOrderByIdHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, cancellationToken));

    /// <summary>Creates an order from existing boards.</summary>
    /// <param name="request">The data of the new order.</param>
    [HttpPost]
    [ProducesResponseType<IdResponse>(StatusCodes.Status201Created)]
    [ValidationProblemResponse]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdResponse>> Create(
        CreateOrderRequest request,
        [FromServices] CreateOrderHandler handler,
        CancellationToken cancellationToken) =>
        ToCreated(await handler.HandleAsync(request, cancellationToken), nameof(GetById), created => new { id = created.Id });

    /// <summary>Updates an order, adding and removing boards.</summary>
    /// <param name="id">The identifier of the order.</param>
    /// <param name="request">The new data of the order.</param>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<IdResponse>(StatusCodes.Status200OK)]
    [ValidationProblemResponse]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdResponse>> Update(
        [NotEmptyGuid] Guid id,
        UpdateOrderRequest request,
        [FromServices] UpdateOrderHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, request, cancellationToken));

    /// <summary>Deletes an order. Its boards are released, not deleted.</summary>
    /// <param name="id">The identifier of the order.</param>
    [HttpDelete("{id:guid}")]
    [ValidationProblemResponse]
    [NoContentResponse]
    [ProblemResponse(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(
        [NotEmptyGuid] Guid id,
        [FromServices] DeleteOrderHandler handler,
        CancellationToken cancellationToken) =>
        ToNoContent(await handler.HandleAsync(id, cancellationToken));
}
