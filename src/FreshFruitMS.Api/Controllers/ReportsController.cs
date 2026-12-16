using System.Globalization;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Reports.DTOs;
using FreshFruitMS.Application.Features.Reports.Queries;
using FreshFruitMS.Domain.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreshFruitMS.Api.Controllers;

[ApiController]
[Route("api/v1/reports")]
[Authorize]
public sealed class ReportsController(ISender sender, IReportExportService exporter) : ControllerBase
{
    private const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("dashboard")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<DashboardReportDto>>> Dashboard(
        [FromQuery] GetDashboardReportQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<DashboardReportDto>.Ok(result));
    }

    [HttpGet("revenue")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<RevenueReportDto>>> Revenue(
        [FromQuery] GetRevenueReportQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<RevenueReportDto>.Ok(result));
    }

    [HttpGet("stock-flow")]
    [Authorize(Policy = "ViewInventoryReports")]
    public async Task<ActionResult<ApiResponse<StockFlowReportDto>>> StockFlow(
        [FromQuery] GetStockFlowReportQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<StockFlowReportDto>.Ok(result));
    }

    [HttpGet("waste")]
    [Authorize(Policy = "ViewInventoryReports")]
    public async Task<ActionResult<ApiResponse<WasteReportDto>>> Waste(
        [FromQuery] GetWasteReportQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<WasteReportDto>.Ok(result));
    }

    [HttpGet("product-performance")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<ProductPerformanceReportDto>>> ProductPerformance(
        [FromQuery] GetProductPerformanceReportQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<ProductPerformanceReportDto>.Ok(result));
    }

    [HttpGet("{reportName}/export.xlsx")]
    [Authorize(Policy = "ViewInventoryReports")]
    public async Task<IActionResult> ExportExcel(
        string reportName,
        [FromQuery] ReportExportRequest request,
        CancellationToken cancellationToken)
    {
        if ((!User.IsInRole("Admin") && !User.IsInRole("Warehouse")) ||
            (IsFinancialReport(reportName) && !User.IsInRole("Admin")))
        {
            return Forbid();
        }

        var report = await GetExportTableAsync(reportName, request, cancellationToken);
        var content = exporter.ExportExcel(report.Title, report.Headers, report.Rows);
        return File(content, ExcelContentType, $"{report.FileName}.xlsx");
    }

    [HttpGet("{reportName}/export.pdf")]
    [Authorize(Policy = "ViewInventoryReports")]
    public async Task<IActionResult> ExportPdf(
        string reportName,
        [FromQuery] ReportExportRequest request,
        CancellationToken cancellationToken)
    {
        if ((!User.IsInRole("Admin") && !User.IsInRole("Warehouse")) ||
            (IsFinancialReport(reportName) && !User.IsInRole("Admin")))
        {
            return Forbid();
        }

        var report = await GetExportTableAsync(reportName, request, cancellationToken);
        var content = exporter.ExportPdf(report.Title, report.Headers, report.Rows);
        return File(content, "application/pdf", $"{report.FileName}.pdf");
    }

    private async Task<ReportExportTable> GetExportTableAsync(
        string reportName,
        ReportExportRequest request,
        CancellationToken cancellationToken)
    {
        switch (reportName.ToLowerInvariant())
        {
            case "revenue":
            {
                var report = await sender.Send(new GetRevenueReportQuery(
                    request.FromDate,
                    request.ToDate,
                    request.CategoryId,
                    request.Channel,
                    request.EmployeeId,
                    request.Granularity), cancellationToken);
                var headers = new[] { "Period", "Revenue", "COGS", "Gross profit", "Margin %" };
                var rows = report.Periods.Select(item => (IReadOnlyList<string>)[
                    item.Period.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Format(item.Revenue),
                    Format(item.CostOfGoodsSold),
                    Format(item.GrossProfit),
                    Format(item.GrossMarginPercent)]).ToList();
                return new ReportExportTable("Revenue and Gross Profit", "revenue", headers, rows);
            }
            case "stock-flow":
            {
                var report = await sender.Send(new GetStockFlowReportQuery(
                    request.FromDate,
                    request.ToDate,
                    request.CategoryId,
                    request.Channel,
                    request.EmployeeId), cancellationToken);
                var headers = new[]
                {
                    "SKU", "Product", "Opening qty", "Received qty", "Sold qty", "Waste qty",
                    "Adjustment qty", "Closing qty", "Closing value"
                };
                var rows = report.Items.Select(item => (IReadOnlyList<string>)[
                    item.SkuCode,
                    item.ProductName,
                    Format(item.OpeningQuantity),
                    Format(item.ReceivedQuantity),
                    Format(item.SoldQuantity),
                    Format(item.WasteQuantity),
                    Format(item.AdjustmentQuantity),
                    Format(item.ClosingQuantity),
                    Format(item.ClosingValue)]).ToList();
                return new ReportExportTable("Stock In Out Balance", "stock-flow", headers, rows);
            }
            case "waste":
            {
                var report = await sender.Send(new GetWasteReportQuery(
                    request.FromDate,
                    request.ToDate,
                    request.CategoryId,
                    request.EmployeeId), cancellationToken);
                var headers = new[]
                {
                    "Batch", "SKU", "Product", "Expiry", "Available qty", "Reserved qty", "Cost price"
                };
                var rows = report.ExpiringBatches.Select(item => (IReadOnlyList<string>)[
                    item.BatchCode,
                    item.SkuCode,
                    item.ProductName,
                    item.ExpDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Format(item.AvailableQuantity),
                    Format(item.ReservedQuantity),
                    Format(item.CostPrice)]).ToList();
                return new ReportExportTable(
                    $"Expiry and Waste Rate - {report.WasteRatePercent:0.##}%",
                    "waste-expiry",
                    headers,
                    rows);
            }
            case "product-performance":
            {
                var report = await sender.Send(new GetProductPerformanceReportQuery(
                    request.FromDate,
                    request.ToDate,
                    request.CategoryId,
                    request.Channel,
                    request.EmployeeId), cancellationToken);
                var headers = new[] { "List", "SKU", "Product", "Quantity sold", "Revenue", "Current stock", "Stock value" };
                var rows = report.BestSellers.Select((item, index) => MakeProductRow("Best seller", index + 1, item))
                    .Concat(report.SlowMovers.Select((item, index) => MakeProductRow("Slow mover", index + 1, item)))
                    .ToList();
                return new ReportExportTable("Product Performance", "product-performance", headers, rows);
            }
            default:
                throw new EntityNotFoundException(
                    "Report",
                    "Choose revenue, stock-flow, waste, or product-performance.");
        }
    }

    private static bool IsFinancialReport(string name) =>
        name.Equals("revenue", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("product-performance", StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyList<string> MakeProductRow(
        string kind,
        int rank,
        ProductPerformanceLineDto item) =>
    [
        $"{kind} #{rank}",
        item.SkuCode,
        item.ProductName,
        Format(item.QuantitySold),
        Format(item.Revenue),
        Format(item.CurrentStock),
        Format(item.StockValue)
    ];

    private static string Format(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private sealed record ReportExportTable(
        string Title,
        string FileName,
        IReadOnlyList<string> Headers,
        IReadOnlyList<IReadOnlyList<string>> Rows);
}

public sealed record ReportExportRequest(
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    Guid? CategoryId = null,
    FreshFruitMS.Domain.Enums.OrderChannel? Channel = null,
    Guid? EmployeeId = null,
    string Granularity = "day");
