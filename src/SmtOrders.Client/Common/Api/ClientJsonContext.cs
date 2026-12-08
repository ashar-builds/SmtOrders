using System.Text.Json.Serialization;
using SmtOrders.Contracts.Boards;
using SmtOrders.Contracts.Common;
using SmtOrders.Contracts.Components;
using SmtOrders.Contracts.Orders;

namespace SmtOrders.Client.Common.Api;

[JsonSourceGenerationOptions(
    NumberHandling = JsonNumberHandling.Strict,
    PropertyNameCaseInsensitive = false,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(IdResponse))]
[JsonSerializable(typeof(ApiProblem))]
[JsonSerializable(typeof(CreateComponentRequest))]
[JsonSerializable(typeof(UpdateComponentRequest))]
[JsonSerializable(typeof(ComponentResponse))]
[JsonSerializable(typeof(PagedResponse<ComponentResponse>))]
[JsonSerializable(typeof(CreateBoardRequest))]
[JsonSerializable(typeof(UpdateBoardRequest))]
[JsonSerializable(typeof(BoardResponse))]
[JsonSerializable(typeof(PagedResponse<BoardResponse>))]
[JsonSerializable(typeof(CreateOrderRequest))]
[JsonSerializable(typeof(UpdateOrderRequest))]
[JsonSerializable(typeof(OrderResponse))]
[JsonSerializable(typeof(PagedResponse<OrderResponse>))]
internal sealed partial class ClientJsonContext : JsonSerializerContext;
