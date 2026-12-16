using FreshFruitMS.Application.Features.Reports.DTOs;
using FreshFruitMS.Domain.Enums;
using MediatR;

namespace FreshFruitMS.Application.Features.Reports.Queries;

public sealed record GetRevenueReportQuery(
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    Guid? CategoryId = null,
    OrderChannel? Channel = null,
    Guid? EmployeeId = null,
    string Granularity = "day") : IRequest<RevenueReportDto>;

public sealed record GetStockFlowReportQuery(
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    Guid? CategoryId = null,
    OrderChannel? Channel = null,
    Guid? EmployeeId = null) : IRequest<StockFlowReportDto>;

public sealed record GetWasteReportQuery(
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    Guid? CategoryId = null,
    Guid? EmployeeId = null) : IRequest<WasteReportDto>;

public sealed record GetProductPerformanceReportQuery(
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    Guid? CategoryId = null,
    OrderChannel? Channel = null,
    Guid? EmployeeId = null) : IRequest<ProductPerformanceReportDto>;

public sealed record GetDashboardReportQuery(
    DateOnly? FromDate = null,
    DateOnly? ToDate = null) : IRequest<DashboardReportDto>;
