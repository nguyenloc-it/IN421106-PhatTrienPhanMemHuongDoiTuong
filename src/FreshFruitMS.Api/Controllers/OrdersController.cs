using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Abstractions;
using FreshFruitMS.Application.Features.Orders.Commands;
using FreshFruitMS.Application.Features.Orders.DTOs;
using FreshFruitMS.Application.Features.Orders.Queries;
using FreshFruitMS.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreshFruitMS.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
[Authorize]
public sealed class OrdersController(ISender sender, IReportExportService exporter) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Admin,Cashier,Warehouse")]
    public async Task<ActionResult<ApiResponse<PagedResult<OrderSummaryDto>>>> Get(
        [FromQuery] GetOrdersQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<OrderSummaryDto>>.Ok(result));
    }

    [HttpGet("{id:guid}")]
    [Authorize(Roles = "Admin,Cashier,Warehouse")]
    public async Task<ActionResult<ApiResponse<OrderDetailsDto>>> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetOrderByIdQuery(id), cancellationToken);
        return Ok(ApiResponse<OrderDetailsDto>.Ok(result));
    }

    [HttpGet("{id:guid}/invoice.pdf")]
    [Authorize(Roles = "Admin,Cashier")]
    public async Task<IActionResult> Invoice(
        Guid id,
        CancellationToken cancellationToken)
    {
        var order = await sender.Send(new GetOrderByIdQuery(id), cancellationToken);
        var rows = order.Items.Select(item => (IReadOnlyList<string>)[
                item.SkuCode,
                item.ProductName,
                item.Quantity.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                item.UnitPrice.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture),
                item.LineTotal.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)])
            .Append((IReadOnlyList<string>)[
                "TOTAL", "", "", "",
                order.TotalAmount.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)])
            .ToList();
        var content = exporter.ExportPdf(
            $"Invoice {order.OrderCode}",
            ["SKU", "Product", "Quantity", "Unit price", "Amount"],
            rows);
        return File(content, "application/pdf", $"invoice-{order.OrderCode}.pdf");
    }

    [HttpPost]
    [Authorize(Policy = "OperatePosAndOrders")]
    public async Task<ActionResult<ApiResponse<OrderDetailsDto>>> Create(
        [FromBody] CreateOrderCommand command,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command with { IdempotencyKey = idempotencyKey }, cancellationToken);
        return Ok(ApiResponse<OrderDetailsDto>.Ok(result));
    }

    [HttpPut("{id:guid}/confirm")]
    [Authorize(Policy = "OperatePosAndOrders")]
    public Task<ActionResult<ApiResponse<OrderDetailsDto>>> Confirm(
        Guid id,
        CancellationToken cancellationToken) =>
        Transition(id, OrderStatus.Confirmed, cancellationToken);

    [HttpPut("{id:guid}/packing")]
    [Authorize(Policy = "PackOrders")]
    public Task<ActionResult<ApiResponse<OrderDetailsDto>>> StartPacking(
        Guid id,
        CancellationToken cancellationToken) =>
        Transition(id, OrderStatus.Packing, cancellationToken);

    [HttpPut("{id:guid}/shipping")]
    [Authorize(Roles = "Admin,Cashier,Warehouse")]
    public Task<ActionResult<ApiResponse<OrderDetailsDto>>> Ship(
        Guid id,
        CancellationToken cancellationToken) =>
        Transition(id, OrderStatus.Shipping, cancellationToken);

    [HttpPut("{id:guid}/complete")]
    [Authorize(Policy = "OperatePosAndOrders")]
    public Task<ActionResult<ApiResponse<OrderDetailsDto>>> Complete(
        Guid id,
        CancellationToken cancellationToken) =>
        Transition(id, OrderStatus.Completed, cancellationToken);

    [HttpPut("{id:guid}/cancel")]
    [Authorize(Policy = "OperatePosAndOrders")]
    public async Task<ActionResult<ApiResponse<OrderDetailsDto>>> Cancel(
        Guid id,
        [FromBody] CancelOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new CancelOrderCommand(id, request.Reason), cancellationToken);
        return Ok(ApiResponse<OrderDetailsDto>.Ok(result));
    }

    [HttpPost("{id:guid}/returns")]
    [Authorize(Policy = "PackOrders")]
    public async Task<ActionResult<ApiResponse<ReturnRequestDto>>> RequestReturn(
        Guid id,
        [FromBody] CreateOrderReturnRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new CreateOrderReturnCommand(id, request.Reason, request.Items),
            cancellationToken);
        return Ok(ApiResponse<ReturnRequestDto>.Ok(result));
    }

    [HttpPut("returns/{returnRequestId:guid}/review")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<ReturnRequestDto>>> ReviewReturn(
        Guid returnRequestId,
        [FromBody] ReviewReturnRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new ReviewOrderReturnCommand(returnRequestId, request.Approve),
            cancellationToken);
        return Ok(ApiResponse<ReturnRequestDto>.Ok(result));
    }

    private async Task<ActionResult<ApiResponse<OrderDetailsDto>>> Transition(
        Guid id,
        OrderStatus nextStatus,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new TransitionOrderCommand(id, nextStatus), cancellationToken);
        return Ok(ApiResponse<OrderDetailsDto>.Ok(result));
    }
}

public sealed record CancelOrderRequest(string Reason);
public sealed record CreateOrderReturnRequest(string Reason, IReadOnlyList<CreateReturnLine> Items);
public sealed record ReviewReturnRequest(bool Approve);
