using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Features.Inventory;
using FreshFruitMS.Application.Features.Inventory.Handlers;
using FreshFruitMS.Application.Features.Orders.Commands;
using FreshFruitMS.Application.Features.Orders.DTOs;
using FreshFruitMS.Domain.Entities;
using FreshFruitMS.Domain.Enums;
using FreshFruitMS.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Orders.Handlers;

public sealed class CreateOrderReturnHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<CreateOrderReturnCommand, ReturnRequestDto>
{
    public async Task<ReturnRequestDto> Handle(
        CreateOrderReturnCommand request,
        CancellationToken cancellationToken)
    {
        CreateOrderHandler.EnsureRole(currentUser.Role, "Admin", "Warehouse");
        var userId = CreateOrderHandler.RequireUserId(currentUser);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var order = await TransitionOrderHandler.LoadOrderForUpdateAsync(db, request.OrderId, cancellationToken);
        if (order.Status is not (OrderStatus.Shipping or OrderStatus.Completed or OrderStatus.Returned))
        {
            throw new BusinessRuleException("Only a shipping or returned order can request an additional return.");
        }

        if ((order.Status is OrderStatus.Completed or OrderStatus.Returned) &&
            (order.CompletedAt is null || DateTime.UtcNow > order.CompletedAt.Value.AddHours(24)))
        {
            throw new BusinessRuleException("Fresh fruit orders can only be returned within 24 hours of completion.");
        }

        foreach (var line in request.Items)
        {
            var orderItem = order.Items.SingleOrDefault(item => item.Id == line.OrderItemId)
                ?? throw new BusinessRuleException("A return line does not belong to this order.");
            var allocation = orderItem.BatchAllocations.SingleOrDefault(item => item.BatchId == line.BatchId)
                ?? throw new BusinessRuleException("A return batch was not allocated to the selected order line.");
            var alreadyRequested = await db.ReturnRequestItems
                .Where(item => item.OrderItemId == line.OrderItemId &&
                               item.BatchId == line.BatchId &&
                               item.ReturnRequest.Status != ReturnStatus.Rejected)
                .SumAsync(item => (decimal?)item.Quantity, cancellationToken) ?? 0;
            if (line.Quantity > allocation.AllocatedQty - alreadyRequested)
            {
                throw new BusinessRuleException("Return quantity exceeds the unreturned quantity from the original batch.");
            }

            if (line.Condition == ReturnItemCondition.Saleable && allocation.Batch.ExpDate < BusinessDate.Today)
            {
                throw new BusinessRuleException("Expired batches cannot be marked as saleable on return.");
            }
        }

        var returnRequest = new ReturnRequest
        {
            Order = order,
            RequestedBy = userId,
            Reason = request.Reason.Trim(),
            Status = ReturnStatus.Requested
        };
        foreach (var line in request.Items)
        {
            returnRequest.Items.Add(new ReturnRequestItem
            {
                OrderItemId = line.OrderItemId,
                BatchId = line.BatchId,
                Quantity = line.Quantity,
                Condition = line.Condition,
                Note = line.Note?.Trim()
            });
        }

        order.TransitionTo(OrderStatus.ReturnRequested);
        db.ReturnRequests.Add(returnRequest);
        CreateOrderHandler.AddAuditLog(db, userId, "OrderReturnRequested", order.Id, new
        {
            returnRequest.Reason,
            request.Items
        }, currentUser.IpAddress);
        await CreateOrderHandler.SaveInventoryChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ReturnMapping.ToDto(returnRequest);
    }
}

public sealed class ReviewOrderReturnHandler(IAppDbContext db, ICurrentUserService currentUser)
    : IRequestHandler<ReviewOrderReturnCommand, ReturnRequestDto>
{
    public async Task<ReturnRequestDto> Handle(
        ReviewOrderReturnCommand request,
        CancellationToken cancellationToken)
    {
        CreateOrderHandler.EnsureRole(currentUser.Role, "Admin");
        var userId = CreateOrderHandler.RequireUserId(currentUser);
        var orderId = await db.ReturnRequests
            .Where(item => item.Id == request.ReturnRequestId)
            .Select(item => item.OrderId)
            .SingleOrDefaultAsync(cancellationToken);
        if (orderId == Guid.Empty)
        {
            throw new EntityNotFoundException("ReturnRequest", request.ReturnRequestId);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var order = await TransitionOrderHandler.LoadOrderForUpdateAsync(db, orderId, cancellationToken);
        var returnRequest = await db.ReturnRequests
            .Include(item => item.Order)
            .Include(item => item.Items)
                .ThenInclude(item => item.OrderItem)
                    .ThenInclude(item => item.Product)
            .Include(item => item.Items)
                .ThenInclude(item => item.Batch)
            .SingleAsync(item => item.Id == request.ReturnRequestId, cancellationToken);
        if (returnRequest.Status != ReturnStatus.Requested ||
            order.Status != OrderStatus.ReturnRequested)
        {
            throw new BusinessRuleException("This return request has already been reviewed or the order changed.");
        }

        returnRequest.ReviewedBy = userId;
        returnRequest.ReviewedAt = DateTime.UtcNow;
        if (!request.Approve)
        {
            var hadCompletedReturn = await db.ReturnRequests.AnyAsync(
                item => item.OrderId == order.Id && item.Status == ReturnStatus.Completed,
                cancellationToken);
            returnRequest.Status = ReturnStatus.Rejected;
            order.Status = hadCompletedReturn
                ? OrderStatus.Returned
                : order.CompletedAt is null ? OrderStatus.Shipping : OrderStatus.Completed;
            await AddAuditAndSaveAsync(db, currentUser, order, returnRequest, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ReturnMapping.ToDto(returnRequest);
        }

        var today = BusinessDate.Today;
        var accepted = returnRequest.Items
            .Where(item => item.Condition == ReturnItemCondition.Saleable && item.Batch.ExpDate >= today)
            .ToArray();
        foreach (var item in accepted)
        {
            item.Batch.AvailableQty += item.Quantity;
            item.Batch.Status = InventoryHandlersHelpers.GetBatchStatus(
                item.Batch.ExpDate,
                item.Batch.AvailableQty,
                item.Batch.ReservedQty,
                today);
        }

        var returnIn = new InventoryVoucher
        {
            VoucherCode = await ImportStockHandler.NextCodeAsync(db.InventoryVouchers, "RT", today, cancellationToken),
            TransactionType = InventoryTransactionType.ReturnIn,
            OrderId = order.Id,
            Order = order,
            Status = InventoryVoucherStatus.Completed,
            ReasonNote = $"Saleable return {order.OrderCode}",
            CreatedBy = userId,
            ApprovedBy = userId,
            CompletedAt = DateTime.UtcNow
        };
        foreach (var item in returnRequest.Items)
        {
            var unitCost = item.OrderItem.BatchAllocations
                .Where(allocation => allocation.BatchId == item.BatchId)
                .Select(allocation => allocation.UnitCostSnapshot)
                .Single();
            var totalCost = item.Quantity * unitCost;
            returnIn.Items.Add(new InventoryVoucherItem
            {
                ProductId = item.OrderItem.ProductId,
                BatchId = item.BatchId,
                Batch = item.Batch,
                Quantity = item.Quantity,
                UnitCost = unitCost,
                TotalCost = totalCost,
                StockDelta = item.Quantity
            });
            returnIn.TotalCostValue += totalCost;
        }

        db.InventoryVouchers.Add(returnIn);
        var wasteItems = returnRequest.Items
            .Where(item => !accepted.Contains(item))
            .ToArray();
        if (wasteItems.Length > 0)
        {
            var wasteVoucher = new InventoryVoucher
            {
                VoucherCode = await ImportStockHandler.NextCodeAsync(db.InventoryVouchers, "PX", today, cancellationToken),
                TransactionType = InventoryTransactionType.ExportWaste,
                OrderId = order.Id,
                Order = order,
                Status = InventoryVoucherStatus.Completed,
                ReasonNote = $"Damaged/expired order return {order.OrderCode}",
                CreatedBy = userId,
                ApprovedBy = userId,
                CompletedAt = DateTime.UtcNow
            };
            foreach (var item in wasteItems)
            {
                var unitCost = item.OrderItem.BatchAllocations
                    .Where(allocation => allocation.BatchId == item.BatchId)
                    .Select(allocation => allocation.UnitCostSnapshot)
                    .Single();
                var totalCost = item.Quantity * unitCost;
                wasteVoucher.Items.Add(new InventoryVoucherItem
                {
                    ProductId = item.OrderItem.ProductId,
                    BatchId = item.BatchId,
                    Batch = item.Batch,
                    Quantity = item.Quantity,
                    UnitCost = unitCost,
                    TotalCost = totalCost,
                    StockDelta = -item.Quantity
                });
                wasteVoucher.TotalCostValue += totalCost;
            }

            db.InventoryVouchers.Add(wasteVoucher);
        }

        returnRequest.Status = ReturnStatus.Completed;
        order.TransitionTo(OrderStatus.Returned);
        if (order.CompletedAt is not null)
        {
            var previousRefund = await db.ReturnRequestItems
                .Where(item => item.ReturnRequest.OrderId == order.Id &&
                               item.ReturnRequestId != returnRequest.Id &&
                               item.ReturnRequest.Status == ReturnStatus.Completed)
                .SumAsync(item => item.Quantity * item.OrderItem.UnitPrice, cancellationToken);
            var refundAmount = previousRefund +
                               returnRequest.Items.Sum(item => item.Quantity * item.OrderItem.UnitPrice);
            order.PaymentStatus = refundAmount >= order.TotalAmount
                ? PaymentStatus.Refunded
                : PaymentStatus.PartiallyRefunded;
        }
        await AddAuditAndSaveAsync(db, currentUser, order, returnRequest, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ReturnMapping.ToDto(returnRequest);
    }

    private static async Task AddAuditAndSaveAsync(
        IAppDbContext db,
        ICurrentUserService currentUser,
        Order order,
        ReturnRequest request,
        CancellationToken cancellationToken)
    {
        CreateOrderHandler.AddAuditLog(db, request.ReviewedBy!.Value,
            request.Status == ReturnStatus.Rejected ? "OrderReturnRejected" : "OrderReturnApproved",
            order.Id,
            new
            {
                ReturnRequestId = request.Id,
                ReturnStatus = request.Status,
                OrderStatus = order.Status,
                order.PaymentStatus
            },
            currentUser.IpAddress);
        await CreateOrderHandler.SaveInventoryChangesAsync(db, cancellationToken);
    }
}

internal static class ReturnMapping
{
    public static ReturnRequestDto ToDto(ReturnRequest request) =>
        new(
            request.Id,
            request.OrderId,
            request.Order.OrderCode,
            request.Status,
            request.Reason,
            request.RequestedAt,
            request.ReviewedAt,
            request.Items.Select(item => new ReturnRequestLineDto(
                item.OrderItemId,
                item.OrderItem.Product.SkuCode,
                item.OrderItem.Product.ProductName,
                item.Batch.BatchCode,
                item.Quantity,
                item.Condition,
                item.Note)).ToList());
}
