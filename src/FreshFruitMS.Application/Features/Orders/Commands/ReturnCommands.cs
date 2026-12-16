using FreshFruitMS.Application.Features.Orders.DTOs;
using FreshFruitMS.Domain.Enums;
using MediatR;

namespace FreshFruitMS.Application.Features.Orders.Commands;

public sealed record CreateReturnLine(
    Guid OrderItemId,
    Guid BatchId,
    decimal Quantity,
    ReturnItemCondition Condition,
    string? Note = null);

public sealed record CreateOrderReturnCommand(
    Guid OrderId,
    string Reason,
    IReadOnlyList<CreateReturnLine> Items) : IRequest<ReturnRequestDto>;

public sealed record ReviewOrderReturnCommand(
    Guid ReturnRequestId,
    bool Approve) : IRequest<ReturnRequestDto>;
