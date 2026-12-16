using FreshFruitMS.Domain.Enums;

namespace FreshFruitMS.Application.Features.Orders.DTOs;

public sealed record OrderSummaryDto(
    Guid Id,
    string OrderCode,
    OrderChannel Channel,
    OrderStatus Status,
    decimal TotalAmount,
    decimal TotalCogs,
    PaymentMethod PaymentMethod,
    PaymentStatus PaymentStatus,
    string? CustomerName,
    DateTime CreatedAt,
    string? CreatedByName,
    int ItemCount);

public sealed record OrderAllocationDto(
    Guid BatchId,
    string BatchCode,
    DateOnly ExpDate,
    decimal Quantity,
    decimal UnitCostSnapshot);

public sealed record OrderItemDto(
    Guid Id,
    Guid ProductId,
    string SkuCode,
    string ProductName,
    decimal Quantity,
    decimal UnitPrice,
    decimal UnitCostSnapshot,
    decimal LineTotal,
    IReadOnlyList<OrderAllocationDto> Allocations);

public sealed record OrderDetailsDto(
    Guid Id,
    string OrderCode,
    OrderChannel Channel,
    OrderStatus Status,
    decimal TotalAmount,
    decimal TotalCogs,
    PaymentMethod PaymentMethod,
    PaymentStatus PaymentStatus,
    string? CustomerName,
    string? CustomerPhone,
    string? DeliveryAddress,
    string? CancelReason,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    string? CreatedByName,
    IReadOnlyList<OrderItemDto> Items);
