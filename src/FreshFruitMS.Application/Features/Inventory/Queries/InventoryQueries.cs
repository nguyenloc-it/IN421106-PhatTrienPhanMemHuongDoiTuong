using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Inventory.DTOs;
using FreshFruitMS.Domain.Enums;
using MediatR;

namespace FreshFruitMS.Application.Features.Inventory.Queries;

public sealed record GetBatchesQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Search = null,
    Guid? ProductId = null,
    BatchStatus? Status = null,
    string SortBy = "expDate",
    string SortDirection = "asc") : IRequest<PagedResult<BatchDto>>;

public sealed record GetInventoryVouchersQuery(
    int PageNumber = 1,
    int PageSize = 20,
    InventoryTransactionType? TransactionType = null,
    Guid? SupplierId = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    string? Search = null,
    InventoryVoucherStatus? Status = null,
    string SortBy = "createdAt",
    string SortDirection = "desc") : IRequest<PagedResult<InventoryVoucherDto>>;

public sealed record GetLowStockQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Search = null,
    Guid? CategoryId = null,
    string SortBy = "availableQty",
    string SortDirection = "asc") : IRequest<PagedResult<StockLevelDto>>;
