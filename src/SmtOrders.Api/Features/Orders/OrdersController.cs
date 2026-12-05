using Microsoft.AspNetCore.Mvc;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Controllers;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Orders;
using SmtOrders.Contracts.Validation;

namespace SmtOrders.Api.Features.Orders;

/// <summary>Manages orders and, through them, the boards and components they contain.</summary>
[Route("api/orders")]
public sealed class OrdersController : ApiControllerBase
{
    /// <summary>Gets all orders with their boards and components.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<OrderResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetAll(
        [FromServices] GetOrdersHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(cancellationToken));

    /// <summary>Gets an order with its boards and components.</summary>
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

    /// <summary>Updates an order and replaces the boards it includes.</summary>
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
