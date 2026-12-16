using FreshFruitMS.Domain.Enums;

namespace FreshFruitMS.Application.Features.Orders.DTOs;

public sealed record ReturnRequestLineDto(
    Guid OrderItemId,
    string SkuCode,
    string ProductName,
    string BatchCode,
    decimal Quantity,
    ReturnItemCondition Condition,
    string? Note);

public sealed record ReturnRequestDto(
    Guid Id,
    Guid OrderId,
    string OrderCode,
    ReturnStatus Status,
    string Reason,
    DateTime RequestedAt,
    DateTime? ReviewedAt,
    IReadOnlyList<ReturnRequestLineDto> Items);
