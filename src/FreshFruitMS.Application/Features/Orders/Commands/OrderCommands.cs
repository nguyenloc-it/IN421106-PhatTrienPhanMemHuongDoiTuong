using FreshFruitMS.Application.Features.Orders.DTOs;
using FreshFruitMS.Domain.Enums;
using MediatR;

namespace FreshFruitMS.Application.Features.Orders.Commands;

public sealed record CreateOrderLine(Guid ProductId, decimal Quantity);

public sealed record CreateOrderCommand(
    OrderChannel Channel,
    IReadOnlyList<CreateOrderLine> Items,
    PaymentMethod PaymentMethod,
    string? IdempotencyKey = null,
    string? CustomerName = null,
    string? CustomerPhone = null,
    string? DeliveryAddress = null) : IRequest<OrderDetailsDto>;

public sealed record TransitionOrderCommand(Guid OrderId, OrderStatus NextStatus) : IRequest<OrderDetailsDto>;

public sealed record CancelOrderCommand(Guid OrderId, string Reason) : IRequest<OrderDetailsDto>;
