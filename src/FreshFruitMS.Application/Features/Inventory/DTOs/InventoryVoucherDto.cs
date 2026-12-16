namespace FreshFruitMS.Application.Features.Inventory.DTOs;

public sealed record InventoryVoucherDto(
    Guid Id,
    string VoucherCode,
    string TransactionType,
    string Status,
    Guid? SupplierId,
    string? SupplierName,
    decimal TotalCostValue,
    string? ReasonNote,
    Guid CreatedBy,
    DateTime CreatedAt,
    DateTime? CompletedAt,
    int ItemCount);

public sealed record StockLevelDto(
    Guid ProductId,
    string SkuCode,
    string ProductName,
    string UnitOfMeasure,
    decimal AvailableQty,
    decimal ReservedQty,
    decimal MinStock);
