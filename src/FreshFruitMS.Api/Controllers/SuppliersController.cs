using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Suppliers.Commands;
using FreshFruitMS.Application.Features.Suppliers.DTOs;
using FreshFruitMS.Application.Features.Suppliers.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreshFruitMS.Api.Controllers;

[ApiController]
[Route("api/v1/suppliers")]
[Authorize]
public sealed class SuppliersController(ISender sender) : ControllerBase
{
    [HttpGet]
    [Authorize(Policy = "ManageInventory")]
    public async Task<ActionResult<ApiResponse<PagedResult<SupplierDto>>>> Get(
        [FromQuery] GetSuppliersQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<SupplierDto>>.Ok(result));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<SupplierDto>>> Create(
        [FromBody] CreateSupplierCommand command,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return Ok(ApiResponse<SupplierDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Supplier creation returned no result.")));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<SupplierDto>>> Update(
        Guid id,
        [FromBody] UpdateSupplierRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new UpdateSupplierCommand(
                id,
                request.Name,
                request.ContactName,
                request.Phone,
                request.Email,
                request.Address),
            cancellationToken);
        return Ok(ApiResponse<SupplierDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Supplier update returned no result.")));
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<SupplierDto>>> Deactivate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeactivateSupplierCommand(id), cancellationToken);
        return Ok(ApiResponse<SupplierDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Supplier deactivation returned no result.")));
    }
}

public sealed record UpdateSupplierRequest(
    string Name,
    string? ContactName,
    string? Phone,
    string? Email,
    string? Address);
