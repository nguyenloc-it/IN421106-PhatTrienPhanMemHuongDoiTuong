using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Products.Commands;
using FreshFruitMS.Application.Features.Products.DTOs;
using FreshFruitMS.Application.Features.Products.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreshFruitMS.Api.Controllers;

[ApiController]
[Route("api/v1/products")]
[Authorize]
public sealed class ProductsController(ISender sender) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Admin,Cashier,Warehouse")]
    public async Task<ActionResult<ApiResponse<PagedResult<ProductDto>>>> Get(
        [FromQuery] GetProductsQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<ProductDto>>.Ok(result));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> Create(
        [FromBody] CreateProductCommand command,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return Ok(ApiResponse<ProductDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Product creation returned no result.")));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> Update(
        Guid id,
        [FromBody] UpdateProductRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new UpdateProductCommand(
                id,
                request.ProductName,
                request.CategoryId,
                request.UnitOfMeasure,
                request.MinStock,
                request.IsActive),
            cancellationToken);
        return Ok(ApiResponse<ProductDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Product update returned no result.")));
    }

    [HttpPut("{id:guid}/prices")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> UpdatePrices(
        Guid id,
        [FromBody] UpdateProductPriceRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new UpdateProductPriceCommand(
                id,
                request.RetailPrice,
                request.WholesalePrice,
                request.PromoPrice,
                request.ConfirmNegativeMargin),
            cancellationToken);
        return Ok(ApiResponse<ProductDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Product price update returned no result.")));
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> Deactivate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeactivateProductCommand(id), cancellationToken);
        return Ok(ApiResponse<ProductDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Product deactivation returned no result.")));
    }
}

public sealed record UpdateProductRequest(
    string ProductName,
    Guid CategoryId,
    string UnitOfMeasure,
    decimal MinStock,
    bool IsActive);

public sealed record UpdateProductPriceRequest(
    decimal RetailPrice,
    decimal? WholesalePrice,
    decimal? PromoPrice,
    bool ConfirmNegativeMargin);
