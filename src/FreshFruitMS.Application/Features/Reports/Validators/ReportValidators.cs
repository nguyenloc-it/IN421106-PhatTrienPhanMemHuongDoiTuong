using FluentValidation;
using FreshFruitMS.Application.Features.Reports.Queries;

namespace FreshFruitMS.Application.Features.Reports.Validators;

public abstract class ReportRangeValidator<T> : AbstractValidator<T>
{
    protected void ValidateRange(Func<T, DateOnly?> from, Func<T, DateOnly?> to)
    {
        RuleFor(query => from(query))
            .Must((query, fromDate) => fromDate is null || to(query) is null || to(query) >= fromDate)
            .WithMessage("FromDate must be on or before ToDate.");
        RuleFor(query => from(query))
            .Must((query, fromDate) => fromDate is null || to(query) is null ||
                                       to(query)!.Value.DayNumber - fromDate.Value.DayNumber <= 366)
            .WithMessage("Report date range cannot exceed 367 days.");
    }
}

public sealed class GetRevenueReportValidator : ReportRangeValidator<GetRevenueReportQuery>
{
    public GetRevenueReportValidator()
    {
        ValidateRange(query => query.FromDate, query => query.ToDate);
        RuleFor(query => query.Granularity).Must(value => value is "day" or "week" or "month" or "quarter");
    }
}

public sealed class GetStockFlowReportValidator : ReportRangeValidator<GetStockFlowReportQuery>
{
    public GetStockFlowReportValidator() => ValidateRange(query => query.FromDate, query => query.ToDate);
}

public sealed class GetWasteReportValidator : ReportRangeValidator<GetWasteReportQuery>
{
    public GetWasteReportValidator() => ValidateRange(query => query.FromDate, query => query.ToDate);
}

public sealed class GetProductPerformanceReportValidator : ReportRangeValidator<GetProductPerformanceReportQuery>
{
    public GetProductPerformanceReportValidator() =>
        ValidateRange(query => query.FromDate, query => query.ToDate);
}

public sealed class GetDashboardReportValidator : ReportRangeValidator<GetDashboardReportQuery>
{
    public GetDashboardReportValidator() => ValidateRange(query => query.FromDate, query => query.ToDate);
}
