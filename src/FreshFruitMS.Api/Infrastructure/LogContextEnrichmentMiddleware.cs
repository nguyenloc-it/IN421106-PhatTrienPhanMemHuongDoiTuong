using System.Security.Claims;
using Serilog.Context;

namespace FreshFruitMS.Api.Infrastructure;

public sealed class LogContextEnrichmentMiddleware
{
    private const string CorrelationIdHeader = "X-Correlation-ID";
    private readonly RequestDelegate _next;

    public LogContextEnrichmentMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = Guid.TryParse(
            context.Request.Headers[CorrelationIdHeader],
            out var suppliedId)
                ? suppliedId.ToString()
                : context.TraceIdentifier;

        context.Response.Headers[CorrelationIdHeader] = correlationId;

        using (LogContext.PushProperty("CorrelationId", correlationId))
        using (LogContext.PushProperty("UserId", context.User.FindFirstValue(ClaimTypes.NameIdentifier)))
        using (LogContext.PushProperty("IpAddress", context.Connection.RemoteIpAddress?.ToString()))
        {
            await _next(context);
        }
    }
}
