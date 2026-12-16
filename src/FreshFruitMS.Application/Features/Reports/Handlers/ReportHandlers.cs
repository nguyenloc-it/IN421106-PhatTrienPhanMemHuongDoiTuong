using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Features.Inventory;
using FreshFruitMS.Application.Features.Reports.DTOs;
using FreshFruitMS.Application.Features.Reports.Queries;
using FreshFruitMS.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace FreshFruitMS.Application.Features.Reports.Handlers;

public sealed class GetRevenueReportHandler(IAppDbContext db)
    : IRequestHandler<GetRevenueReportQuery, RevenueReportDto>
{
    public async Task<RevenueReportDto> Handle(
        GetRevenueReportQuery request,
        CancellationToken cancellationToken)
    {
        var range = ReportRange.Create(request.FromDate, request.ToDate);
        var query = db.OrderItems.AsNoTracking()
            .Where(item => (item.Order.Status == OrderStatus.Completed ||
                            item.Order.Status == OrderStatus.Returned) &&
                           item.Order.CompletedAt >= range.StartUtc &&
                           item.Order.CompletedAt < range.EndExclusiveUtc);
        if (request.CategoryId is not null)
        {
            query = query.Where(item => item.Product.CategoryId == request.CategoryId);
        }

        if (request.Channel is not null)
        {
            query = query.Where(item => item.Order.Channel == request.Channel);
        }

        if (request.EmployeeId is not null)
        {
            query = query.Where(item => item.Order.CreatedBy == request.EmployeeId);
        }

        var daily = await query
            .Select(item => new
            {
                Date = item.Order.CompletedAt!.Value.AddHours(7).Date,
                Revenue = item.LineTotal - item.ReturnRequestItems
                    .Where(returnItem => returnItem.ReturnRequest.Status == ReturnStatus.Completed)
                    .Sum(returnItem => returnItem.Quantity * item.UnitPrice),
                CostOfGoodsSold = item.BatchAllocations
                    .Sum(allocation => allocation.AllocatedQty * allocation.UnitCostSnapshot) -
                    item.ReturnRequestItems
                    .Where(returnItem => returnItem.ReturnRequest.Status == ReturnStatus.Completed &&
                                         returnItem.Condition == ReturnItemCondition.Saleable)
                    .Sum(returnItem => returnItem.Quantity * item.BatchAllocations
                        .Where(allocation => allocation.BatchId == returnItem.BatchId)
                        .Select(allocation => allocation.UnitCostSnapshot)
                        .FirstOrDefault())
            })
            .GroupBy(item => item.Date)
            .Select(group => new RevenueDay(
                group.Key,
                group.Sum(item => item.Revenue),
                group.Sum(item => item.CostOfGoodsSold)))
            .ToListAsync(cancellationToken);

        var periods = daily
            .GroupBy(day => ReportRange.GetPeriod(DateOnly.FromDateTime(day.Date), request.Granularity))
            .OrderBy(group => group.Key)
            .Select(group =>
            {
                var revenue = group.Sum(day => day.Revenue);
                var cogs = group.Sum(day => day.CostOfGoodsSold);
                var profit = revenue - cogs;
                return new RevenuePeriodDto(group.Key, revenue, cogs, profit, Margin(profit, revenue));
            })
            .ToList();
        var totalRevenue = periods.Sum(item => item.Revenue);
        var totalCogs = periods.Sum(item => item.CostOfGoodsSold);
        var grossProfit = totalRevenue - totalCogs;
        return new RevenueReportDto(
            range.FromDate,
            range.ToDate,
            request.Granularity,
            totalRevenue,
            totalCogs,
            grossProfit,
            Margin(grossProfit, totalRevenue),
            periods);
    }

    internal static decimal Margin(decimal profit, decimal revenue) =>
        revenue == 0 ? 0 : decimal.Round(profit / revenue * 100, 2, MidpointRounding.AwayFromZero);

    private sealed record RevenueDay(DateTime Date, decimal Revenue, decimal CostOfGoodsSold);
}

public sealed class GetStockFlowReportHandler(IAppDbContext db)
    : IRequestHandler<GetStockFlowReportQuery, StockFlowReportDto>
{
    public async Task<StockFlowReportDto> Handle(
        GetStockFlowReportQuery request,
        CancellationToken cancellationToken)
    {
        var range = ReportRange.Create(request.FromDate, request.ToDate);
        var query = db.InventoryVoucherItems.AsNoTracking()
            .Where(item => item.InventoryVoucher.Status == InventoryVoucherStatus.Completed &&
                           item.InventoryVoucher.CompletedAt != null &&
                           item.InventoryVoucher.CompletedAt < range.EndExclusiveUtc);
        if (request.CategoryId is not null)
        {
            query = query.Where(item => item.Product.CategoryId == request.CategoryId);
        }

        if (request.EmployeeId is not null)
        {
            query = query.Where(item => item.InventoryVoucher.CreatedBy == request.EmployeeId);
        }

        if (request.Channel is not null)
        {
            query = query.Where(item =>
                item.InventoryVoucher.TransactionType != InventoryTransactionType.ExportSale ||
                item.InventoryVoucher.Order!.Channel == request.Channel);
        }

        var movements = await query.Select(item => new StockMovement(
                item.ProductId,
                item.Product.SkuCode,
                item.Product.ProductName,
                item.InventoryVoucher.CompletedAt!.Value,
                item.InventoryVoucher.TransactionType,
                item.Quantity,
                item.StockDelta,
                item.UnitCost))
            .ToListAsync(cancellationToken);

        var items = movements
            .GroupBy(movement => new { movement.ProductId, movement.SkuCode, movement.ProductName })
            .Select(group =>
            {
                var opening = group.Where(movement => movement.At < range.StartUtc).ToArray();
                var period = group.Where(movement => movement.At >= range.StartUtc).ToArray();
                var openingQuantity = opening.Sum(Delta);
                var periodDelta = period.Sum(Delta);
                var closingQuantity = openingQuantity + periodDelta;
                var closingValue = opening.Sum(ValueDelta) + period.Sum(ValueDelta);
                return new StockFlowLineDto(
                    group.Key.ProductId,
                    group.Key.SkuCode,
                    group.Key.ProductName,
                    openingQuantity,
                    period.Where(item => item.Type is InventoryTransactionType.Import or InventoryTransactionType.ReturnIn)
                        .Sum(item => item.Quantity),
                    period.Where(item => item.Type == InventoryTransactionType.ExportSale).Sum(item => item.Quantity),
                    period.Where(item => item.Type == InventoryTransactionType.ExportWaste).Sum(item => item.Quantity),
                    period.Where(item => item.Type is InventoryTransactionType.AuditAdjustment or InventoryTransactionType.ExportOther)
                        .Sum(Delta),
                    closingQuantity,
                    closingValue);
            })
            .OrderBy(item => item.SkuCode)
            .ToList();

        return new StockFlowReportDto(range.FromDate, range.ToDate, items);
    }

    private static decimal Delta(StockMovement movement) =>
        movement.Type switch
        {
            InventoryTransactionType.Import => movement.StockDelta ?? movement.Quantity,
            InventoryTransactionType.ReturnIn => movement.StockDelta ?? movement.Quantity,
            InventoryTransactionType.AuditAdjustment => movement.StockDelta ?? 0,
            _ => movement.StockDelta ?? -movement.Quantity
        };

    private static decimal ValueDelta(StockMovement movement) => Delta(movement) * movement.UnitCost;

    private sealed record StockMovement(
        Guid ProductId,
        string SkuCode,
        string ProductName,
        DateTime At,
        InventoryTransactionType Type,
        decimal Quantity,
        decimal? StockDelta,
        decimal UnitCost);
}

public sealed class GetWasteReportHandler(IAppDbContext db)
    : IRequestHandler<GetWasteReportQuery, WasteReportDto>
{
    public async Task<WasteReportDto> Handle(
        GetWasteReportQuery request,
        CancellationToken cancellationToken)
    {
        var range = ReportRange.Create(request.FromDate, request.ToDate);
        var values = await db.InventoryVoucherItems.AsNoTracking()
            .Where(item => item.InventoryVoucher.Status == InventoryVoucherStatus.Completed &&
                           item.InventoryVoucher.CompletedAt >= range.StartUtc &&
                           item.InventoryVoucher.CompletedAt < range.EndExclusiveUtc &&
                           (request.CategoryId == null || item.Product.CategoryId == request.CategoryId) &&
                           (request.EmployeeId == null || item.InventoryVoucher.CreatedBy == request.EmployeeId))
            .GroupBy(item => item.InventoryVoucher.TransactionType)
            .Select(group => new { Type = group.Key, Value = group.Sum(item => item.TotalCost) })
            .ToListAsync(cancellationToken);
        var importedValue = values
            .Where(item => item.Type == InventoryTransactionType.Import)
            .Sum(item => item.Value);
        var wasteValue = values
            .Where(item => item.Type == InventoryTransactionType.ExportWaste)
            .Sum(item => item.Value);

        var today = BusinessDate.Today;
        var expiringBatches = await db.Batches.AsNoTracking()
            .Where(batch => batch.ExpDate >= today &&
                            batch.ExpDate <= today.AddDays(3) &&
                            batch.AvailableQty + batch.ReservedQty > 0 &&
                            (request.CategoryId == null || batch.Product.CategoryId == request.CategoryId))
            .OrderBy(batch => batch.ExpDate)
            .ThenBy(batch => batch.Product.ProductName)
            .Select(batch => new ExpiringBatchReportDto(
                batch.BatchCode,
                batch.Product.SkuCode,
                batch.Product.ProductName,
                batch.ExpDate,
                batch.AvailableQty,
                batch.ReservedQty,
                batch.CostPrice))
            .ToListAsync(cancellationToken);

        return new WasteReportDto(
            range.FromDate,
            range.ToDate,
            importedValue,
            wasteValue,
            importedValue == 0 ? 0 : decimal.Round(wasteValue / importedValue * 100, 2, MidpointRounding.AwayFromZero),
            expiringBatches);
    }
}

public sealed class GetProductPerformanceReportHandler(IAppDbContext db)
    : IRequestHandler<GetProductPerformanceReportQuery, ProductPerformanceReportDto>
{
    public async Task<ProductPerformanceReportDto> Handle(
        GetProductPerformanceReportQuery request,
        CancellationToken cancellationToken)
    {
        var range = ReportRange.Create(request.FromDate, request.ToDate);
        var soldQuery = db.OrderItems.AsNoTracking()
            .Where(item => (item.Order.Status == OrderStatus.Completed ||
                            item.Order.Status == OrderStatus.Returned) &&
                           item.Order.CompletedAt >= range.StartUtc &&
                           item.Order.CompletedAt < range.EndExclusiveUtc);
        if (request.CategoryId is not null)
        {
            soldQuery = soldQuery.Where(item => item.Product.CategoryId == request.CategoryId);
        }

        if (request.Channel is not null)
        {
            soldQuery = soldQuery.Where(item => item.Order.Channel == request.Channel);
        }

        if (request.EmployeeId is not null)
        {
            soldQuery = soldQuery.Where(item => item.Order.CreatedBy == request.EmployeeId);
        }

        var sold = await soldQuery
            .Select(item => new
            {
                item.ProductId,
                item.Product.SkuCode,
                item.Product.ProductName,
                QuantitySold = item.Quantity - item.ReturnRequestItems
                    .Where(returnItem => returnItem.ReturnRequest.Status == ReturnStatus.Completed)
                    .Sum(returnItem => returnItem.Quantity),
                Revenue = item.LineTotal - item.ReturnRequestItems
                    .Where(returnItem => returnItem.ReturnRequest.Status == ReturnStatus.Completed)
                    .Sum(returnItem => returnItem.Quantity * item.UnitPrice)
            })
            .GroupBy(item => new { item.ProductId, item.SkuCode, item.ProductName })
            .Select(group => new
            {
                group.Key.ProductId,
                group.Key.SkuCode,
                group.Key.ProductName,
                QuantitySold = group.Sum(item => item.QuantitySold),
                Revenue = group.Sum(item => item.Revenue)
            })
            .ToListAsync(cancellationToken);
        var stocks = await db.Products.AsNoTracking()
            .Where(product => request.CategoryId == null || product.CategoryId == request.CategoryId)
            .Select(product => new
            {
                product.Id,
                product.SkuCode,
                product.ProductName,
                Stock = product.Batches.Sum(batch => batch.AvailableQty + batch.ReservedQty),
                StockValue = product.Batches.Sum(batch => (batch.AvailableQty + batch.ReservedQty) * batch.CostPrice)
            })
            .ToListAsync(cancellationToken);
        var soldById = sold.ToDictionary(item => item.ProductId);
        var lines = stocks.Select(stock =>
        {
            soldById.TryGetValue(stock.Id, out var item);
            return new ProductPerformanceLineDto(
                stock.Id,
                stock.SkuCode,
                stock.ProductName,
                item?.QuantitySold ?? 0,
                item?.Revenue ?? 0,
                stock.Stock,
                stock.StockValue);
        }).ToList();

        return new ProductPerformanceReportDto(
            range.FromDate,
            range.ToDate,
            lines.OrderByDescending(item => item.Revenue).ThenBy(item => item.SkuCode).Take(10).ToList(),
            lines.Where(item => item.CurrentStock > 0)
                .OrderBy(item => item.QuantitySold)
                .ThenByDescending(item => item.StockValue)
                .Take(10)
                .ToList());
    }
}

public sealed class GetDashboardReportHandler(IAppDbContext db, ISender sender)
    : IRequestHandler<GetDashboardReportQuery, DashboardReportDto>
{
    public async Task<DashboardReportDto> Handle(
        GetDashboardReportQuery request,
        CancellationToken cancellationToken)
    {
        var range = ReportRange.Create(request.FromDate, request.ToDate);
        var revenue = await sender.Send(
            new GetRevenueReportQuery(range.FromDate, range.ToDate),
            cancellationToken);
        var waste = await sender.Send(
            new GetWasteReportQuery(range.FromDate, range.ToDate),
            cancellationToken);
        var completedOrders = await db.Orders.CountAsync(
            order => (order.Status == OrderStatus.Completed || order.Status == OrderStatus.Returned) &&
                     order.CompletedAt >= range.StartUtc &&
                     order.CompletedAt < range.EndExclusiveUtc,
            cancellationToken);
        var lowStockCount = await db.Products.CountAsync(
            product => product.IsActive &&
                       product.Batches.Sum(batch => batch.AvailableQty) <= product.MinStock,
            cancellationToken);

        return new DashboardReportDto(
            range.FromDate,
            range.ToDate,
            revenue.TotalRevenue,
            revenue.GrossProfit,
            completedOrders,
            waste.WasteRatePercent,
            waste.ExpiringBatches.Count,
            lowStockCount);
    }
}

internal sealed record ReportRange(
    DateOnly FromDate,
    DateOnly ToDate,
    DateTime StartUtc,
    DateTime EndExclusiveUtc)
{
    public static ReportRange Create(DateOnly? fromDate, DateOnly? toDate)
    {
        var today = BusinessDate.Today;
        var from = fromDate ?? today.AddDays(-29);
        var to = toDate ?? today;
        return new ReportRange(
            from,
            to,
            BusinessDate.StartOfDayUtc(from),
            BusinessDate.StartOfDayUtc(to.AddDays(1)));
    }

    public static DateOnly GetPeriod(DateOnly day, string granularity) =>
        granularity switch
        {
            "week" => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
            "month" => new DateOnly(day.Year, day.Month, 1),
            "quarter" => new DateOnly(day.Year, ((day.Month - 1) / 3) * 3 + 1, 1),
            _ => day
        };
}
