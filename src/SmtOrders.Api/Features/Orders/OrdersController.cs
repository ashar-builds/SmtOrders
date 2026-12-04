using Microsoft.AspNetCore.Mvc;
using SmtOrders.Api.Common.Api;
using SmtOrders.Api.Common.Controllers;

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
    [ProducesResponseType<OrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetById(
        Guid id,
        [FromServices] GetOrderByIdHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, cancellationToken));

    /// <summary>Creates an order.</summary>
    /// <param name="request">The data of the new order.</param>
    [HttpPost]
    [ProducesResponseType<IdResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IdResponse>> Create(
        CreateOrderRequest request,
        [FromServices] CreateOrderHandler handler,
        CancellationToken cancellationToken) =>
        ToCreated(await handler.HandleAsync(request, cancellationToken), nameof(GetById), created => new { id = created.Id });

    /// <summary>Updates an order.</summary>
    /// <param name="id">The identifier of the order.</param>
    /// <param name="request">The new data of the order.</param>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<IdResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IdResponse>> Update(
        Guid id,
        UpdateOrderRequest request,
        [FromServices] UpdateOrderHandler handler,
        CancellationToken cancellationToken) =>
        ToOk(await handler.HandleAsync(id, request, cancellationToken));

    /// <summary>Deletes an order that has no boards.</summary>
    /// <param name="id">The identifier of the order.</param>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult> Delete(
        Guid id,
        [FromServices] DeleteOrderHandler handler,
        CancellationToken cancellationToken) =>
        ToNoContent(await handler.HandleAsync(id, cancellationToken));
}
