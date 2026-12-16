namespace FreshFruitMS.Application.Features.Reports.DTOs;

public sealed record RevenuePeriodDto(
    DateOnly Period,
    decimal Revenue,
    decimal CostOfGoodsSold,
    decimal GrossProfit,
    decimal GrossMarginPercent);

public sealed record RevenueReportDto(
    DateOnly FromDate,
    DateOnly ToDate,
    string Granularity,
    decimal TotalRevenue,
    decimal TotalCostOfGoodsSold,
    decimal GrossProfit,
    decimal GrossMarginPercent,
    IReadOnlyList<RevenuePeriodDto> Periods);

public sealed record StockFlowLineDto(
    Guid ProductId,
    string SkuCode,
    string ProductName,
    decimal OpeningQuantity,
    decimal ReceivedQuantity,
    decimal SoldQuantity,
    decimal WasteQuantity,
    decimal AdjustmentQuantity,
    decimal ClosingQuantity,
    decimal ClosingValue);

public sealed record StockFlowReportDto(
    DateOnly FromDate,
    DateOnly ToDate,
    IReadOnlyList<StockFlowLineDto> Items);

public sealed record ExpiringBatchReportDto(
    string BatchCode,
    string SkuCode,
    string ProductName,
    DateOnly ExpDate,
    decimal AvailableQuantity,
    decimal ReservedQuantity,
    decimal CostPrice);

public sealed record WasteReportDto(
    DateOnly FromDate,
    DateOnly ToDate,
    decimal ImportedValue,
    decimal WasteValue,
    decimal WasteRatePercent,
    IReadOnlyList<ExpiringBatchReportDto> ExpiringBatches);

public sealed record ProductPerformanceLineDto(
    Guid ProductId,
    string SkuCode,
    string ProductName,
    decimal QuantitySold,
    decimal Revenue,
    decimal CurrentStock,
    decimal StockValue);

public sealed record ProductPerformanceReportDto(
    DateOnly FromDate,
    DateOnly ToDate,
    IReadOnlyList<ProductPerformanceLineDto> BestSellers,
    IReadOnlyList<ProductPerformanceLineDto> SlowMovers);

public sealed record DashboardReportDto(
    DateOnly FromDate,
    DateOnly ToDate,
    decimal Revenue,
    decimal GrossProfit,
    int CompletedOrders,
    decimal WasteRatePercent,
    int ExpiringBatchCount,
    int LowStockProductCount);
