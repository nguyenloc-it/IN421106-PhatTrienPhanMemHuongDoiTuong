using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Inventory;
using FreshFruitMS.Application.Features.Inventory.Handlers;
using FreshFruitMS.Application.Features.Orders.Commands;
using FreshFruitMS.Application.Features.Orders.DTOs;
using FreshFruitMS.Application.Features.Orders.Queries;
using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Domain.Exceptions;
using FreshFruitMS.Domain.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Orders.Handlers;

public sealed class CreateOrderHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<CreateOrderCommand, OrderDetailsDto>
{
    public async Task<OrderDetailsDto> Handle(
        CreateOrderCommand request,
        CancellationToken cancellationToken)
    {
        var userId = RequireUserId(currentUser);
        EnsureRole(currentUser.Role, "Admin", "Cashier");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var fingerprint = CreateFingerprint(request);
        if (request.Channel == OrderChannel.Pos && request.IdempotencyKey is not null)
        {
            var idempotencyKey = request.IdempotencyKey.Trim();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtext({idempotencyKey})::bigint)",
                cancellationToken);
            var existing = await db.Orders.SingleOrDefaultAsync(
                order => order.IdempotencyKey == idempotencyKey,
                cancellationToken);
            if (existing is not null)
            {
                if (!string.Equals(existing.RequestFingerprint, fingerprint, StringComparison.Ordinal))
                {
                    throw new BusinessRuleException("The Idempotency-Key was already used with a different order payload.");
                }

                var previous = await TransitionOrderHandler.LoadOrderAsync(db, existing.Id, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return OrderMapping.ToDetailsDto(previous);
            }
        }

        var productIds = request.Items.Select(line => line.ProductId).ToArray();
        var products = await db.Products
            .Where(product => productIds.Contains(product.Id) && product.IsActive)
            .ToDictionaryAsync(product => product.Id, cancellationToken);
        if (products.Count != productIds.Length)
        {
            throw new EntityNotFoundException("Product", "One or more products were not found or are inactive.");
        }

        var today = BusinessDate.Today;
        var order = new Order
        {
            OrderCode = $"ORD-{today:yyyyMMdd}-{Guid.NewGuid():N}"[..21],
            IdempotencyKey = request.Channel == OrderChannel.Pos ? request.IdempotencyKey?.Trim() : null,
            RequestFingerprint = request.Channel == OrderChannel.Pos ? fingerprint : null,
            Channel = request.Channel,
            Status = request.Channel == OrderChannel.Pos ? OrderStatus.Completed : OrderStatus.Pending,
            CustomerName = request.CustomerName?.Trim(),
            CustomerPhone = request.CustomerPhone?.Trim(),
            DeliveryAddress = request.DeliveryAddress?.Trim(),
            CreatedBy = userId,
            PaymentMethod = request.PaymentMethod,
            PaymentStatus = request.Channel == OrderChannel.Pos ? PaymentStatus.Paid : PaymentStatus.Pending
        };

        foreach (var line in request.Items)
        {
            var product = products[line.ProductId];
            var unitPrice = product.PromoPrice ?? product.RetailPrice;
            var orderItem = new OrderItem
            {
                ProductId = product.Id,
                Product = product,
                Quantity = line.Quantity,
                UnitPrice = unitPrice,
                LineTotal = decimal.Round(unitPrice * line.Quantity, 0, MidpointRounding.AwayFromZero)
            };
            order.Items.Add(orderItem);
            order.TotalAmount += orderItem.LineTotal;
        }

        if (request.Channel == OrderChannel.Pos)
        {
            await AllocateStockAsync(db, order, reserved: false, today, cancellationToken);
            order.CompletedAt = DateTime.UtcNow;
            AddSaleVoucher(db, order, userId, today, cancellationToken);
        }

        db.Orders.Add(order);
        AddAuditLog(db, userId, "OrderCreated", order.Id, new
        {
            order.OrderCode,
            order.Channel,
            order.TotalAmount,
            order.PaymentMethod,
            Items = request.Items
        }, currentUser.IpAddress);

        await SaveInventoryChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return OrderMapping.ToDetailsDto(order);
    }

    internal static async Task AllocateStockAsync(
        IAppDbContext db,
        Order order,
        bool reserved,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var productIds = order.Items.Select(item => item.ProductId).Distinct().Order().ToArray();
        var batches = await db.Batches
            .FromSqlInterpolated($"""
                SELECT batches.*, xmin
                FROM batches
                WHERE product_id = ANY({productIds})
                  AND status <> 'Expired'
                  AND available_qty > 0
                ORDER BY product_id, exp_date, id
                FOR UPDATE
                """)
            .ToListAsync(cancellationToken);

        foreach (var orderItem in order.Items.OrderBy(item => item.ProductId))
        {
            decimal costTotal = 0;
            var allocations = FefoStockAllocator.Plan(
                batches.Where(batch => batch.ProductId == orderItem.ProductId),
                orderItem.Quantity,
                today);
            foreach (var allocation in allocations)
            {
                var batch = allocation.Batch;
                batch.AvailableQty -= allocation.Quantity;
                if (reserved)
                {
                    batch.ReservedQty += allocation.Quantity;
                }

                batch.Status = InventoryHandlersHelpers.GetBatchStatus(
                    batch.ExpDate,
                    batch.AvailableQty,
                    batch.ReservedQty,
                    today);
                orderItem.BatchAllocations.Add(new OrderBatchAllocation
                {
                    Batch = batch,
                    AllocatedQty = allocation.Quantity,
                    UnitCostSnapshot = allocation.UnitCostSnapshot
                });
                costTotal += allocation.Quantity * allocation.UnitCostSnapshot;
            }

            orderItem.UnitCostSnapshot = decimal.Round(costTotal / orderItem.Quantity, 0, MidpointRounding.AwayFromZero);
            order.TotalCogs += costTotal;
        }
    }

    internal static void AddSaleVoucher(
        IAppDbContext db,
        Order order,
        Guid userId,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var voucher = new InventoryVoucher
        {
            VoucherCode = $"PX-{today:yyyyMMdd}-{Guid.NewGuid():N}"[..20],
            TransactionType = InventoryTransactionType.ExportSale,
            OrderId = order.Id,
            Order = order,
            Status = InventoryVoucherStatus.Completed,
            ReasonNote = $"Order {order.OrderCode}",
            CreatedBy = userId,
            CompletedAt = DateTime.UtcNow
        };

        foreach (var orderItem in order.Items)
        {
            foreach (var allocation in orderItem.BatchAllocations)
            {
                var cost = allocation.AllocatedQty * allocation.UnitCostSnapshot;
                voucher.Items.Add(new InventoryVoucherItem
                {
                    ProductId = orderItem.ProductId,
                    BatchId = allocation.BatchId,
                    Batch = allocation.Batch,
                    Quantity = allocation.AllocatedQty,
                    UnitCost = allocation.UnitCostSnapshot,
                    TotalCost = cost,
                    StockDelta = -allocation.AllocatedQty
                });
                voucher.TotalCostValue += cost;
            }
        }

        db.InventoryVouchers.Add(voucher);
    }

    internal static void EnsureRole(string? role, params string[] allowedRoles)
    {
        if (role is null || !allowedRoles.Contains(role, StringComparer.OrdinalIgnoreCase))
        {
            throw new UnauthorizedException("Your role is not permitted to perform this order operation.");
        }
    }

    internal static Guid RequireUserId(ICurrentUserService currentUser) =>
        currentUser.UserId ?? throw new UnauthorizedException("An authenticated user is required.");

    internal static void AddAuditLog(
        IAppDbContext db,
        Guid userId,
        string action,
        Guid entityId,
        object newValues,
        string? ipAddress)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            EntityName = nameof(Order),
            EntityId = entityId.ToString(),
            NewValues = JsonDocument.Parse(JsonSerializer.Serialize(newValues)),
            IpAddress = ipAddress
        });
    }

    internal static async Task SaveInventoryChangesAsync(IAppDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new BusinessRuleException("Inventory changed during order processing. Retry the operation.");
        }
    }

    private static string CreateFingerprint(CreateOrderCommand request)
    {
        var payload = JsonSerializer.Serialize(new
        {
            request.Channel,
            Items = request.Items.OrderBy(item => item.ProductId).Select(item => new
            {
                item.ProductId,
                item.Quantity
            }),
            request.PaymentMethod,
            CustomerName = request.CustomerName?.Trim(),
            CustomerPhone = request.CustomerPhone?.Trim(),
            DeliveryAddress = request.DeliveryAddress?.Trim()
        });
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
    }
}

public sealed class TransitionOrderHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<TransitionOrderCommand, OrderDetailsDto>
{
    public async Task<OrderDetailsDto> Handle(
        TransitionOrderCommand request,
        CancellationToken cancellationToken)
    {
        var userId = CreateOrderHandler.RequireUserId(currentUser);
        var nextStatus = request.NextStatus;
        var allowedRoles = nextStatus switch
        {
            OrderStatus.Confirmed or OrderStatus.Completed => new[] { "Admin", "Cashier" },
            OrderStatus.Packing => new[] { "Admin", "Warehouse" },
            OrderStatus.Shipping => new[] { "Admin", "Warehouse", "Cashier" },
            _ => Array.Empty<string>()
        };
        CreateOrderHandler.EnsureRole(currentUser.Role, allowedRoles);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var order = await LoadOrderForUpdateAsync(db, request.OrderId, cancellationToken);
        if (nextStatus == OrderStatus.Confirmed)
        {
            await CreateOrderHandler.AllocateStockAsync(
                db,
                order,
                reserved: true,
                BusinessDate.Today,
                cancellationToken);
        }
        else if (nextStatus == OrderStatus.Shipping)
        {
            foreach (var allocation in order.Items.SelectMany(item => item.BatchAllocations))
            {
                allocation.Batch.ReservedQty -= allocation.AllocatedQty;
                if (allocation.Batch.ReservedQty < 0)
                {
                    throw new BusinessRuleException("Reserved inventory is inconsistent; order shipment was stopped.");
                }

                allocation.Batch.Status = InventoryHandlersHelpers.GetBatchStatus(
                    allocation.Batch.ExpDate,
                    allocation.Batch.AvailableQty,
                    allocation.Batch.ReservedQty,
                    BusinessDate.Today);
            }

            CreateOrderHandler.AddSaleVoucher(db, order, userId, BusinessDate.Today, cancellationToken);
        }

        order.TransitionTo(nextStatus);
        if (nextStatus == OrderStatus.Completed)
        {
            order.PaymentStatus = PaymentStatus.Paid;
        }

        CreateOrderHandler.AddAuditLog(db, userId, "OrderStatusChanged", order.Id, new
        {
            order.Status,
            order.PaymentStatus
        }, currentUser.IpAddress);
        await CreateOrderHandler.SaveInventoryChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return OrderMapping.ToDetailsDto(order);
    }

    internal static async Task<Order> LoadOrderAsync(IAppDbContext db, Guid id, CancellationToken cancellationToken) =>
        await db.Orders
            .AsSplitQuery()
            .Include(order => order.CreatedByUser)
            .Include(order => order.Items)
                .ThenInclude(item => item.Product)
            .Include(order => order.Items)
                .ThenInclude(item => item.BatchAllocations)
                    .ThenInclude(allocation => allocation.Batch)
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken)
        ?? throw new EntityNotFoundException("Order", id);

    internal static async Task<Order> LoadOrderForUpdateAsync(
        IAppDbContext db,
        Guid id,
        CancellationToken cancellationToken) =>
        await db.Orders
            .FromSqlInterpolated($"SELECT orders.* FROM orders WHERE id = {id} FOR UPDATE")
            .AsSplitQuery()
            .Include(order => order.CreatedByUser)
            .Include(order => order.Items)
                .ThenInclude(item => item.Product)
            .Include(order => order.Items)
                .ThenInclude(item => item.BatchAllocations)
                    .ThenInclude(allocation => allocation.Batch)
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken)
        ?? throw new EntityNotFoundException("Order", id);
}

public sealed class CancelOrderHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<CancelOrderCommand, OrderDetailsDto>
{
    public async Task<OrderDetailsDto> Handle(
        CancelOrderCommand request,
        CancellationToken cancellationToken)
    {
        CreateOrderHandler.EnsureRole(currentUser.Role, "Admin", "Cashier");
        var userId = CreateOrderHandler.RequireUserId(currentUser);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var order = await TransitionOrderHandler.LoadOrderForUpdateAsync(db, request.OrderId, cancellationToken);

        if (order.Status is OrderStatus.Confirmed or OrderStatus.Packing)
        {
            foreach (var allocation in order.Items.SelectMany(item => item.BatchAllocations))
            {
                allocation.Batch.ReservedQty -= allocation.AllocatedQty;
                allocation.Batch.AvailableQty += allocation.AllocatedQty;
                allocation.Batch.Status = InventoryHandlersHelpers.GetBatchStatus(
                    allocation.Batch.ExpDate,
                    allocation.Batch.AvailableQty,
                    allocation.Batch.ReservedQty,
                    BusinessDate.Today);
            }
        }

        order.Cancel(request.Reason);
        CreateOrderHandler.AddAuditLog(db, userId, "OrderCancelled", order.Id, new
        {
            order.CancelReason,
            order.Status
        }, currentUser.IpAddress);
        await CreateOrderHandler.SaveInventoryChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return OrderMapping.ToDetailsDto(order);
    }
}

public sealed class GetOrdersHandler(IAppDbContext db)
    : IRequestHandler<GetOrdersQuery, PagedResult<OrderSummaryDto>>
{
    public async Task<PagedResult<OrderSummaryDto>> Handle(
        GetOrdersQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.Orders.AsNoTracking().Include(order => order.CreatedByUser)
            .Include(order => order.Items).AsQueryable();
        if (request.Channel is not null)
        {
            query = query.Where(order => order.Channel == request.Channel);
        }

        if (request.Status is not null)
        {
            query = query.Where(order => order.Status == request.Status);
        }

        if (request.EmployeeId is not null)
        {
            query = query.Where(order => order.CreatedBy == request.EmployeeId);
        }

        if (request.FromDate is not null)
        {
            var from = BusinessDate.StartOfDayUtc(request.FromDate.Value);
            query = query.Where(order => order.CreatedAt >= from);
        }

        if (request.ToDate is not null)
        {
            var until = BusinessDate.StartOfDayUtc(request.ToDate.Value.AddDays(1));
            query = query.Where(order => order.CreatedAt < until);
        }

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim().ToLower();
            query = query.Where(order =>
                order.OrderCode.ToLower().Contains(search) ||
                (order.CustomerName != null && order.CustomerName.ToLower().Contains(search)) ||
                (order.CustomerPhone != null && order.CustomerPhone.Contains(search)));
        }

        query = (request.SortBy, request.SortDirection) switch
        {
            ("orderCode", "desc") => query.OrderByDescending(order => order.OrderCode),
            ("orderCode", _) => query.OrderBy(order => order.OrderCode),
            ("totalAmount", "desc") => query.OrderByDescending(order => order.TotalAmount),
            ("totalAmount", _) => query.OrderBy(order => order.TotalAmount),
            ("status", "desc") => query.OrderByDescending(order => order.Status),
            ("status", _) => query.OrderBy(order => order.Status),
            ("createdAt", "asc") => query.OrderBy(order => order.CreatedAt),
            _ => query.OrderByDescending(order => order.CreatedAt)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(order => new OrderSummaryDto(
                order.Id,
                order.OrderCode,
                order.Channel,
                order.Status,
                order.TotalAmount,
                order.TotalCogs,
                order.PaymentMethod,
                order.PaymentStatus,
                order.CustomerName,
                order.CreatedAt,
                order.CreatedByUser == null ? null : order.CreatedByUser.FullName,
                order.Items.Count))
            .ToListAsync(cancellationToken);

        return new PagedResult<OrderSummaryDto>(items, request.PageNumber, request.PageSize, totalCount);
    }
}

public sealed class GetOrderByIdHandler(IAppDbContext db)
    : IRequestHandler<GetOrderByIdQuery, OrderDetailsDto>
{
    public async Task<OrderDetailsDto> Handle(
        GetOrderByIdQuery request,
        CancellationToken cancellationToken)
    {
        var order = await TransitionOrderHandler.LoadOrderAsync(db, request.Id, cancellationToken);
        return OrderMapping.ToDetailsDto(order);
    }
}

internal static class OrderMapping
{
    public static OrderDetailsDto ToDetailsDto(Order order) =>
        new(
            order.Id,
            order.OrderCode,
            order.Channel,
            order.Status,
            order.TotalAmount,
            order.TotalCogs,
            order.PaymentMethod,
            order.PaymentStatus,
            order.CustomerName,
            order.CustomerPhone,
            order.DeliveryAddress,
            order.CancelReason,
            order.CreatedAt,
            order.CompletedAt,
            order.CreatedByUser?.FullName,
            order.Items.Select(item => new OrderItemDto(
                item.Id,
                item.ProductId,
                item.Product.SkuCode,
                item.Product.ProductName,
                item.Quantity,
                item.UnitPrice,
                item.UnitCostSnapshot,
                item.LineTotal,
                item.BatchAllocations.Select(allocation => new OrderAllocationDto(
                    allocation.BatchId,
                    allocation.Batch.BatchCode,
                    allocation.Batch.ExpDate,
                    allocation.AllocatedQty,
                    allocation.UnitCostSnapshot)).ToList()))
                .ToList());
}
