using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Orders.DTOs;
using FreshFruitMS.Domain.Enums;
using MediatR;

namespace FreshFruitMS.Application.Features.Orders.Queries;

public sealed record GetOrdersQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Search = null,
    OrderChannel? Channel = null,
    OrderStatus? Status = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    Guid? EmployeeId = null,
    string SortBy = "createdAt",
    string SortDirection = "desc") : IRequest<PagedResult<OrderSummaryDto>>;

public sealed record GetOrderByIdQuery(Guid Id) : IRequest<OrderDetailsDto>;
