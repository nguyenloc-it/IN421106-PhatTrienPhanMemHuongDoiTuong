using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Inventory.DTOs;
using MediatR;

namespace FreshFruitMS.Application.Features.Inventory.Commands;

public sealed record ImportStockLine(
    Guid ProductId,
    decimal Quantity,
    decimal UnitCost,
    DateOnly MfgDate,
    DateOnly ExpDate);

public sealed record ImportStockCommand(
    Guid SupplierId,
    IReadOnlyList<ImportStockLine> Items) : IRequest<Result<InventoryVoucherDto>>;

public sealed record StockAuditLine(Guid BatchId, decimal CountedQty);

public sealed record CreateStockAuditCommand(
    string ReasonNote,
    IReadOnlyList<StockAuditLine> Items) : IRequest<Result<InventoryVoucherDto>>;

public sealed record WasteVoucherLine(Guid BatchId, decimal Quantity);

public sealed record CreateWasteVoucherCommand(
    string ReasonNote,
    IReadOnlyList<WasteVoucherLine> Items) : IRequest<Result<InventoryVoucherDto>>;

public sealed record ApproveWasteVoucherCommand(Guid Id) : IRequest<Result<InventoryVoucherDto>>;
