using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Inventory.Commands;
using FreshFruitMS.Application.Features.Inventory.DTOs;
using FreshFruitMS.Application.Features.Inventory.Queries;
using FreshFruitMS.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreshFruitMS.Api.Controllers;

[ApiController]
[Route("api/v1/inventory")]
[Authorize]
public sealed class InventoryController(ISender sender) : ControllerBase
{
    [HttpGet("batches")]
    [Authorize(Policy = "ManageInventory")]
    public async Task<ActionResult<ApiResponse<PagedResult<BatchDto>>>> GetBatches(
        [FromQuery] GetBatchesQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<BatchDto>>.Ok(result));
    }

    [HttpGet("batches/expiring")]
    [Authorize(Policy = "ViewExpiringBatches")]
    public async Task<ActionResult<ApiResponse<PagedResult<BatchDto>>>> GetExpiringBatches(
        [FromQuery] GetBatchesQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query with { Status = BatchStatus.NearExpiry }, cancellationToken);
        return Ok(ApiResponse<PagedResult<BatchDto>>.Ok(result));
    }

    [HttpGet("vouchers")]
    [Authorize(Policy = "ManageInventory")]
    public async Task<ActionResult<ApiResponse<PagedResult<InventoryVoucherDto>>>> GetVouchers(
        [FromQuery] GetInventoryVouchersQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<InventoryVoucherDto>>.Ok(result));
    }

    [HttpGet("low-stock")]
    [Authorize(Policy = "ManageInventory")]
    public async Task<ActionResult<ApiResponse<PagedResult<StockLevelDto>>>> GetLowStock(
        [FromQuery] GetLowStockQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<StockLevelDto>>.Ok(result));
    }

    [HttpPost("import")]
    [Authorize(Policy = "ManageInventory")]
    public async Task<ActionResult<ApiResponse<InventoryVoucherDto>>> Import(
        [FromBody] ImportStockCommand command,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return Ok(ApiResponse<InventoryVoucherDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Inventory import returned no result.")));
    }

    [HttpPost("audit")]
    [Authorize(Policy = "ManageInventory")]
    public async Task<ActionResult<ApiResponse<InventoryVoucherDto>>> AuditStock(
        [FromBody] CreateStockAuditCommand command,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return Ok(ApiResponse<InventoryVoucherDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Stock audit returned no result.")));
    }

    [HttpPost("waste")]
    [Authorize(Policy = "ManageInventory")]
    public async Task<ActionResult<ApiResponse<InventoryVoucherDto>>> CreateWasteVoucher(
        [FromBody] CreateWasteVoucherCommand command,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return Ok(ApiResponse<InventoryVoucherDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Waste voucher creation returned no result.")));
    }

    [HttpPut("vouchers/{id:guid}/approve")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<InventoryVoucherDto>>> ApproveWasteVoucher(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new ApproveWasteVoucherCommand(id), cancellationToken);
        return Ok(ApiResponse<InventoryVoucherDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Waste voucher approval returned no result.")));
    }
}
