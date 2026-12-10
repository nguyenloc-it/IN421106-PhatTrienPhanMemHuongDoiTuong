using EduHub.Application.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.API.Middleware;

// Xử lý lỗi toàn cục: mọi exception chưa bắt đều đi qua đây và trở thành ProblemDetails (RFC 9457).
public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment env) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        // TODO [Nhiệm vụ 6]
        //  1. Đổi exception sang mã trạng thái: NotFoundException -> 404, ConflictException -> 409,
        //     BusinessRuleException -> 400, còn lại -> 500 (switch expression).
        //  2. Ghi log: lỗi 500 dùng LogError(ex, ...) kèm stack trace; lỗi nghiệp vụ chỉ cần LogWarning.
        //  3. Dựng ProblemDetails { Status, Title, Detail, Instance = ctx.Request.Path } và thêm Extensions["traceId"].
        //     Lỗi 500 ngoài môi trường Development: không trả ex.Message ra ngoài.
        //  4. ctx.Response.StatusCode = status; ghi JSON với content type "application/problem+json"; return true.

        var (status, title) = ex switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Not Found"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            BusinessRuleException => (StatusCodes.Status400BadRequest, "Bad Request"),
            _ => (StatusCodes.Status500InternalServerError, "Internal Server Error")
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(ex, "Lỗi hệ thống chưa được xử lý tại {Path} (TraceId: {TraceId})",
                ctx.Request.Path, ctx.TraceIdentifier);
        }
        else
        {
            logger.LogWarning("Lỗi nghiệp vụ {StatusCode} tại {Path}: {Message}",
                status, ctx.Request.Path, ex.Message);
        }

        var detail = status == StatusCodes.Status500InternalServerError && !env.IsDevelopment()
            ? "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."
            : ex.Message;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = ctx.Request.Path
        };
        problem.Extensions["traceId"] = ctx.TraceIdentifier;

        ctx.Response.StatusCode = status;
        await ctx.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: ct);

        return true;
    }
}