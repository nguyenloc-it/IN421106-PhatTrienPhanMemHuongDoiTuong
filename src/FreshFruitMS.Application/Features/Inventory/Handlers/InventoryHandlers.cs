using System.Text.Json;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Inventory;
using FreshFruitMS.Application.Features.Inventory.Commands;
using FreshFruitMS.Application.Features.Inventory.DTOs;
using FreshFruitMS.Application.Features.Inventory.Queries;
using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Inventory.Handlers;

public sealed class ImportStockHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<ImportStockCommand, Result<InventoryVoucherDto>>
{
    public async Task<Result<InventoryVoucherDto>> Handle(
        ImportStockCommand request,
        CancellationToken cancellationToken)
    {
        var createdBy = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated user is required to receive inventory.");
        var supplier = await db.Suppliers.SingleOrDefaultAsync(
            item => item.Id == request.SupplierId && item.IsActive,
            cancellationToken) ?? throw new EntityNotFoundException("Supplier", request.SupplierId);
        var productIds = request.Items.Select(item => item.ProductId).Distinct().ToArray();
        var products = await db.Products
            .Where(product => productIds.Contains(product.Id) && product.IsActive)
            .ToDictionaryAsync(product => product.Id, cancellationToken);
        if (products.Count != productIds.Length)
        {
            throw new EntityNotFoundException("Product", "One or more product IDs were not found or are inactive.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var today = BusinessDate.Today;
        var voucher = new InventoryVoucher
        {
            VoucherCode = await NextCodeAsync(db.InventoryVouchers, "PN", today, cancellationToken),
            TransactionType = InventoryTransactionType.Import,
            SupplierId = supplier.Id,
            Supplier = supplier,
            Status = InventoryVoucherStatus.Completed,
            CreatedBy = createdBy,
            CompletedAt = DateTime.UtcNow
        };
        var nextBatchCode = await NextBatchCodeAsync(db, today, cancellationToken);

        for (var index = 0; index < request.Items.Count; index++)
        {
            var line = request.Items[index];
            var product = products[line.ProductId];
            var batch = new Batch
            {
                BatchCode = nextBatchCode,
                ProductId = product.Id,
                Product = product,
                MfgDate = line.MfgDate,
                ExpDate = line.ExpDate,
                CostPrice = line.UnitCost,
                InitialQty = line.Quantity,
                AvailableQty = line.Quantity,
                Status = InventoryHandlersHelpers.GetBatchStatus(line.ExpDate, line.Quantity, 0, today)
            };
            var item = new InventoryVoucherItem
            {
                ProductId = product.Id,
                Product = product,
                Batch = batch,
                Quantity = line.Quantity,
                UnitCost = line.UnitCost,
                TotalCost = line.Quantity * line.UnitCost
            };
            batch.InventoryVoucherItems.Add(item);
            voucher.Items.Add(item);
            db.Batches.Add(batch);
            voucher.TotalCostValue += item.TotalCost;
            if (index + 1 < request.Items.Count)
            {
                nextBatchCode = IncrementSequenceCode(nextBatchCode, "LOT", today);
            }
        }

        db.InventoryVouchers.Add(voucher);
        db.AuditLogs.Add(new AuditLog
        {
            UserId = createdBy,
            Action = "InventoryImported",
            EntityName = nameof(InventoryVoucher),
            EntityId = voucher.Id.ToString(),
            NewValues = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                voucher.VoucherCode,
                voucher.SupplierId,
                voucher.TotalCostValue,
                Items = request.Items
            })),
            IpAddress = currentUser.IpAddress
        });

        await InventoryHandlersHelpers.SaveInventoryChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<InventoryVoucherDto>.Success(voucher.ToDto(supplier.Name));
    }

    internal static async Task<string> NextCodeAsync(
        IQueryable<InventoryVoucher> vouchers,
        string prefix,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var codePrefix = $"{prefix}-{today:yyyyMMdd}-";
        var codes = await vouchers
            .Where(voucher => voucher.VoucherCode.StartsWith(codePrefix))
            .Select(voucher => voucher.VoucherCode)
            .ToListAsync(cancellationToken);
        var next = codes
            .Select(code => int.TryParse(code.AsSpan(codePrefix.Length), out var number) ? number : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;
        if (next > 999)
        {
            throw new BusinessRuleException($"Daily {prefix} voucher sequence is exhausted.");
        }

        return $"{codePrefix}{next:000}";
    }

    internal static async Task<string> NextBatchCodeAsync(
        IAppDbContext db,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var codePrefix = $"LOT-{today:yyyyMMdd}-";
        var codes = await db.Batches
            .Where(batch => batch.BatchCode.StartsWith(codePrefix))
            .Select(batch => batch.BatchCode)
            .ToListAsync(cancellationToken);
        var next = codes
            .Select(code => int.TryParse(code.AsSpan(codePrefix.Length), out var number) ? number : 0)
            .DefaultIfEmpty(0)
            .Max() + 1;
        if (next > 999)
        {
            throw new BusinessRuleException("Daily batch sequence is exhausted.");
        }

        return $"{codePrefix}{next:000}";
    }

    private static string IncrementSequenceCode(string currentCode, string prefix, DateOnly today)
    {
        var codePrefix = $"{prefix}-{today:yyyyMMdd}-";
        var current = int.Parse(currentCode.AsSpan(codePrefix.Length));
        if (current >= 999)
        {
            throw new BusinessRuleException("Daily batch sequence is exhausted.");
        }

        return $"{codePrefix}{current + 1:000}";
    }
}

public sealed class CreateStockAuditHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<CreateStockAuditCommand, Result<InventoryVoucherDto>>
{
    public async Task<Result<InventoryVoucherDto>> Handle(
        CreateStockAuditCommand request,
        CancellationToken cancellationToken)
    {
        var createdBy = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated user is required to adjust inventory.");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var batchIds = request.Items.Select(item => item.BatchId).ToArray();
        var batches = await db.Batches
            .Include(batch => batch.Product)
            .Where(batch => batchIds.Contains(batch.Id))
            .ToDictionaryAsync(batch => batch.Id, cancellationToken);
        if (batches.Count != batchIds.Length)
        {
            throw new EntityNotFoundException("Batch", "One or more batch IDs were not found.");
        }

        var adjustments = new List<(Batch Batch, decimal Delta)>();
        foreach (var line in request.Items)
        {
            var batch = batches[line.BatchId];
            var bookQty = batch.AvailableQty + batch.ReservedQty;
            var delta = line.CountedQty - bookQty;
            if (line.CountedQty < batch.ReservedQty)
            {
                throw new BusinessRuleException(
                    $"Counted quantity for batch {batch.BatchCode} is less than reserved stock.");
            }

            if (delta < 0 && Math.Abs(delta) > batch.InitialQty * 0.02m)
            {
                throw new BusinessRuleException(
                    $"Shortage for batch {batch.BatchCode} exceeds the 2% natural-shrinkage allowance.");
            }

            if (delta < 0 &&
                string.Equals(currentUser.Role, "Warehouse", StringComparison.OrdinalIgnoreCase) &&
                !request.ReasonNote.Contains("Hao hụt tự nhiên", StringComparison.OrdinalIgnoreCase))
            {
                throw new BusinessRuleException(
                    "Warehouse staff must use the 'Hao hụt tự nhiên' reason for stock shortages.");
            }

            if (delta != 0)
            {
                adjustments.Add((batch, delta));
            }
        }

        if (adjustments.Count == 0)
        {
            throw new BusinessRuleException("The stock audit did not identify any quantity differences.");
        }

        var today = BusinessDate.Today;
        var voucher = new InventoryVoucher
        {
            VoucherCode = await ImportStockHandler.NextCodeAsync(
                db.InventoryVouchers,
                "KK",
                today,
                cancellationToken),
            TransactionType = InventoryTransactionType.AuditAdjustment,
            Status = InventoryVoucherStatus.Completed,
            ReasonNote = request.ReasonNote.Trim(),
            CreatedBy = createdBy,
            CompletedAt = DateTime.UtcNow
        };

        foreach (var (batch, delta) in adjustments)
        {
            batch.AvailableQty += delta;
            batch.Status = InventoryHandlersHelpers.GetBatchStatus(
                batch.ExpDate,
                batch.AvailableQty,
                batch.ReservedQty,
                today);
            var quantity = Math.Abs(delta);
            var item = new InventoryVoucherItem
            {
                ProductId = batch.ProductId,
                Product = batch.Product,
                BatchId = batch.Id,
                Batch = batch,
                Quantity = quantity,
                UnitCost = batch.CostPrice,
                TotalCost = quantity * batch.CostPrice,
                StockDelta = delta
            };
            voucher.Items.Add(item);
            voucher.TotalCostValue += item.TotalCost;
        }

        db.InventoryVouchers.Add(voucher);
        db.AuditLogs.Add(new AuditLog
        {
            UserId = createdBy,
            Action = "InventoryStockAudited",
            EntityName = nameof(InventoryVoucher),
            EntityId = voucher.Id.ToString(),
            NewValues = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                voucher.VoucherCode,
                voucher.ReasonNote,
                Adjustments = adjustments.Select(item => new
                {
                    item.Batch.Id,
                    item.Batch.BatchCode,
                    item.Delta
                })
            })),
            IpAddress = currentUser.IpAddress
        });

        await InventoryHandlersHelpers.SaveInventoryChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<InventoryVoucherDto>.Success(voucher.ToDto(null));
    }
}

public sealed class CreateWasteVoucherHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<CreateWasteVoucherCommand, Result<InventoryVoucherDto>>
{
    private const decimal ApprovalThreshold = 500_000m;

    public async Task<Result<InventoryVoucherDto>> Handle(
        CreateWasteVoucherCommand request,
        CancellationToken cancellationToken)
    {
        var createdBy = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated user is required to create a waste voucher.");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var batchIds = request.Items.Select(item => item.BatchId).ToArray();
        var batches = await db.Batches
            .Include(batch => batch.Product)
            .Where(batch => batchIds.Contains(batch.Id))
            .ToDictionaryAsync(batch => batch.Id, cancellationToken);
        if (batches.Count != batchIds.Length)
        {
            throw new EntityNotFoundException("Batch", "One or more waste batches were not found.");
        }

        foreach (var line in request.Items)
        {
            var batch = batches[line.BatchId];
            if (line.Quantity > batch.AvailableQty)
            {
                throw new BusinessRuleException(
                    $"Waste quantity for batch {batch.BatchCode} exceeds available stock.");
            }
        }

        var totalCost = request.Items.Sum(line =>
            line.Quantity * batches[line.BatchId].CostPrice);
        var requiresApproval = totalCost > ApprovalThreshold &&
                               !string.Equals(currentUser.Role, "Admin", StringComparison.OrdinalIgnoreCase);
        var status = requiresApproval
            ? InventoryVoucherStatus.PendingApproval
            : InventoryVoucherStatus.Completed;
        var today = BusinessDate.Today;
        var voucher = new InventoryVoucher
        {
            VoucherCode = await ImportStockHandler.NextCodeAsync(
                db.InventoryVouchers,
                "PX",
                today,
                cancellationToken),
            TransactionType = InventoryTransactionType.ExportWaste,
            Status = status,
            ReasonNote = request.ReasonNote.Trim(),
            CreatedBy = createdBy,
            TotalCostValue = totalCost,
            CompletedAt = requiresApproval ? null : DateTime.UtcNow
        };

        foreach (var line in request.Items)
        {
            var batch = batches[line.BatchId];
            if (!requiresApproval)
            {
                batch.AvailableQty -= line.Quantity;
                batch.Status = InventoryHandlersHelpers.GetBatchStatus(
                    batch.ExpDate,
                    batch.AvailableQty,
                    batch.ReservedQty,
                    today);
            }

            var item = new InventoryVoucherItem
            {
                ProductId = batch.ProductId,
                Product = batch.Product,
                BatchId = batch.Id,
                Batch = batch,
                Quantity = line.Quantity,
                UnitCost = batch.CostPrice,
                TotalCost = line.Quantity * batch.CostPrice,
                StockDelta = requiresApproval ? null : -line.Quantity
            };
            voucher.Items.Add(item);
        }

        db.InventoryVouchers.Add(voucher);
        db.AuditLogs.Add(new AuditLog
        {
            UserId = createdBy,
            Action = requiresApproval ? "WasteVoucherProposed" : "WasteVoucherCompleted",
            EntityName = nameof(InventoryVoucher),
            EntityId = voucher.Id.ToString(),
            NewValues = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                voucher.VoucherCode,
                voucher.Status,
                voucher.TotalCostValue,
                voucher.ReasonNote
            })),
            IpAddress = currentUser.IpAddress
        });
        await InventoryHandlersHelpers.SaveInventoryChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<InventoryVoucherDto>.Success(voucher.ToDto(null));
    }
}

public sealed class ApproveWasteVoucherHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<ApproveWasteVoucherCommand, Result<InventoryVoucherDto>>
{
    public async Task<Result<InventoryVoucherDto>> Handle(
        ApproveWasteVoucherCommand request,
        CancellationToken cancellationToken)
    {
        var approverId = currentUser.UserId
            ?? throw new UnauthorizedException("An authenticated Admin is required to approve waste.");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var voucher = await db.InventoryVouchers
            .Include(item => item.Items)
            .ThenInclude(item => item.Batch)
            .SingleOrDefaultAsync(item => item.Id == request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("InventoryVoucher", request.Id);
        if (voucher.TransactionType != InventoryTransactionType.ExportWaste ||
            voucher.Status != InventoryVoucherStatus.PendingApproval)
        {
            throw new BusinessRuleException("Only a pending waste voucher can be approved.");
        }

        var today = BusinessDate.Today;
        foreach (var item in voucher.Items)
        {
            if (item.Quantity > item.Batch.AvailableQty)
            {
                throw new BusinessRuleException(
                    $"Waste quantity for batch {item.Batch.BatchCode} now exceeds available stock.");
            }

            item.Batch.AvailableQty -= item.Quantity;
            item.Batch.Status = InventoryHandlersHelpers.GetBatchStatus(
                item.Batch.ExpDate,
                item.Batch.AvailableQty,
                item.Batch.ReservedQty,
                today);
            item.StockDelta = -item.Quantity;
        }

        voucher.ApprovedBy = approverId;
        voucher.Status = InventoryVoucherStatus.Completed;
        voucher.CompletedAt = DateTime.UtcNow;
        db.AuditLogs.Add(new AuditLog
        {
            UserId = approverId,
            Action = "WasteVoucherApproved",
            EntityName = nameof(InventoryVoucher),
            EntityId = voucher.Id.ToString(),
            NewValues = JsonDocument.Parse(JsonSerializer.Serialize(new
            {
                voucher.VoucherCode,
                voucher.TotalCostValue,
                voucher.Status
            })),
            IpAddress = currentUser.IpAddress
        });
        await InventoryHandlersHelpers.SaveInventoryChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<InventoryVoucherDto>.Success(voucher.ToDto(null));
    }
}

public sealed class GetBatchesHandler(IAppDbContext db)
    : IRequestHandler<GetBatchesQuery, PagedResult<BatchDto>>
{
    public async Task<PagedResult<BatchDto>> Handle(
        GetBatchesQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.Batches.AsNoTracking().AsQueryable();
        var today = BusinessDate.Today;
        if (request.ProductId is not null)
        {
            query = query.Where(batch => batch.ProductId == request.ProductId);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(batch =>
                batch.BatchCode.ToLower().Contains(search) ||
                batch.Product.SkuCode.ToLower().Contains(search) ||
                batch.Product.ProductName.ToLower().Contains(search));
        }

        if (request.Status is not null)
        {
            query = FilterByStatus(query, request.Status.Value, today);
        }

        query = (request.SortBy, request.SortDirection) switch
        {
            ("batchCode", "desc") => query.OrderByDescending(batch => batch.BatchCode),
            ("batchCode", _) => query.OrderBy(batch => batch.BatchCode),
            ("availableQty", "desc") => query.OrderByDescending(batch => batch.AvailableQty),
            ("availableQty", _) => query.OrderBy(batch => batch.AvailableQty),
            ("expDate", "desc") => query.OrderByDescending(batch => batch.ExpDate),
            _ => query.OrderBy(batch => batch.ExpDate)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var rows = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(batch => new
            {
                batch.Id,
                batch.BatchCode,
                batch.ProductId,
                batch.Product.SkuCode,
                batch.Product.ProductName,
                batch.MfgDate,
                batch.ExpDate,
                batch.CostPrice,
                batch.InitialQty,
                batch.AvailableQty,
                batch.ReservedQty
            })
            .ToListAsync(cancellationToken);
        var items = rows.Select(batch => new BatchDto(
            batch.Id,
            batch.BatchCode,
            batch.ProductId,
            batch.SkuCode,
            batch.ProductName,
            batch.MfgDate,
            batch.ExpDate,
            batch.CostPrice,
            batch.InitialQty,
            batch.AvailableQty,
            batch.ReservedQty,
            InventoryHandlersHelpers.GetBatchStatus(
                batch.ExpDate, batch.AvailableQty, batch.ReservedQty, today).ToString()))
            .ToArray();
        return new PagedResult<BatchDto>(items, request.PageNumber, request.PageSize, totalCount);
    }

    private static IQueryable<Batch> FilterByStatus(
        IQueryable<Batch> query,
        BatchStatus status,
        DateOnly today) =>
        status switch
        {
            BatchStatus.Depleted => query.Where(batch => batch.AvailableQty + batch.ReservedQty <= 0),
            BatchStatus.Expired => query.Where(batch =>
                batch.ExpDate < today && batch.AvailableQty + batch.ReservedQty > 0),
            BatchStatus.NearExpiry => query.Where(batch =>
                batch.ExpDate >= today && batch.ExpDate <= today.AddDays(3) &&
                batch.AvailableQty + batch.ReservedQty > 0),
            _ => query.Where(batch =>
                batch.ExpDate > today.AddDays(3) && batch.AvailableQty + batch.ReservedQty > 0)
        };
}

public sealed class GetInventoryVouchersHandler(IAppDbContext db)
    : IRequestHandler<GetInventoryVouchersQuery, PagedResult<InventoryVoucherDto>>
{
    public async Task<PagedResult<InventoryVoucherDto>> Handle(
        GetInventoryVouchersQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.InventoryVouchers.AsNoTracking().AsQueryable();
        if (request.TransactionType is not null)
        {
            query = query.Where(voucher => voucher.TransactionType == request.TransactionType);
        }

        if (request.SupplierId is not null)
        {
            query = query.Where(voucher => voucher.SupplierId == request.SupplierId);
        }

        if (request.Status is not null)
        {
            query = query.Where(voucher => voucher.Status == request.Status);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(voucher =>
                voucher.VoucherCode.ToLower().Contains(search) ||
                (voucher.ReasonNote != null && voucher.ReasonNote.ToLower().Contains(search)) ||
                (voucher.Supplier != null && voucher.Supplier.Name.ToLower().Contains(search)));
        }

        if (request.FromDate is not null)
        {
            var from = request.FromDate.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(voucher => voucher.CreatedAt >= from);
        }

        if (request.ToDate is not null)
        {
            var through = request.ToDate.Value.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(voucher => voucher.CreatedAt < through);
        }

        query = (request.SortBy, request.SortDirection) switch
        {
            ("voucherCode", "desc") => query.OrderByDescending(voucher => voucher.VoucherCode),
            ("voucherCode", _) => query.OrderBy(voucher => voucher.VoucherCode),
            ("totalCost", "desc") => query.OrderByDescending(voucher => voucher.TotalCostValue),
            ("totalCost", _) => query.OrderBy(voucher => voucher.TotalCostValue),
            ("createdAt", "asc") => query.OrderBy(voucher => voucher.CreatedAt),
            _ => query.OrderByDescending(voucher => voucher.CreatedAt)
        };
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(voucher => new InventoryVoucherDto(
                voucher.Id,
                voucher.VoucherCode,
                voucher.TransactionType.ToString(),
                voucher.Status.ToString(),
                voucher.SupplierId,
                voucher.Supplier == null ? null : voucher.Supplier.Name,
                voucher.TotalCostValue,
                voucher.ReasonNote,
                voucher.CreatedBy,
                voucher.CreatedAt,
                voucher.CompletedAt,
                voucher.Items.Count))
            .ToListAsync(cancellationToken);
        return new PagedResult<InventoryVoucherDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}

public sealed class GetLowStockHandler(IAppDbContext db)
    : IRequestHandler<GetLowStockQuery, PagedResult<StockLevelDto>>
{
    public async Task<PagedResult<StockLevelDto>> Handle(
        GetLowStockQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.Products
            .AsNoTracking()
            .Where(product => product.IsActive)
            .Select(product => new
            {
                Product = product,
                AvailableQty = product.Batches.Sum(batch => batch.AvailableQty),
                ReservedQty = product.Batches.Sum(batch => batch.ReservedQty)
            })
            .Where(row => row.AvailableQty <= row.Product.MinStock);
        if (request.CategoryId is not null)
        {
            query = query.Where(row => row.Product.CategoryId == request.CategoryId);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(row =>
                row.Product.SkuCode.ToLower().Contains(search) ||
                row.Product.ProductName.ToLower().Contains(search));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        query = (request.SortBy, request.SortDirection) switch
        {
            ("productName", "desc") => query.OrderByDescending(row => row.Product.ProductName),
            ("productName", _) => query.OrderBy(row => row.Product.ProductName),
            ("availableQty", "desc") => query.OrderByDescending(row => row.AvailableQty),
            _ => query.OrderBy(row => row.AvailableQty)
        };
        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(row => new StockLevelDto(
                row.Product.Id,
                row.Product.SkuCode,
                row.Product.ProductName,
                row.Product.UnitOfMeasure.ToString(),
                row.AvailableQty,
                row.ReservedQty,
                row.Product.MinStock))
            .ToListAsync(cancellationToken);
        return new PagedResult<StockLevelDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}

internal static class InventoryHandlersHelpers
{
    public static BatchStatus GetBatchStatus(
        DateOnly expDate,
        decimal availableQty,
        decimal reservedQty,
        DateOnly today)
    {
        if (availableQty + reservedQty <= 0)
        {
            return BatchStatus.Depleted;
        }

        if (expDate < today)
        {
            return BatchStatus.Expired;
        }

        return expDate <= today.AddDays(3) ? BatchStatus.NearExpiry : BatchStatus.Normal;
    }

    public static InventoryVoucherDto ToDto(this InventoryVoucher voucher, string? supplierName) =>
        new(voucher.Id, voucher.VoucherCode, voucher.TransactionType.ToString(), voucher.Status.ToString(),
            voucher.SupplierId, supplierName, voucher.TotalCostValue, voucher.ReasonNote, voucher.CreatedBy,
            voucher.CreatedAt, voucher.CompletedAt, voucher.Items.Count);

    public static async Task SaveInventoryChangesAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException("Inventory was updated by another user. Reload the stock and try again.");
        }
    }
}
