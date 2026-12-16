using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Categories.Commands;
using FreshFruitMS.Application.Features.Categories.DTOs;
using FreshFruitMS.Application.Features.Categories.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreshFruitMS.Api.Controllers;

[ApiController]
[Route("api/v1/categories")]
[Authorize]
public sealed class CategoriesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Admin,Cashier,Warehouse")]
    public async Task<ActionResult<ApiResponse<PagedResult<CategoryDto>>>> Get(
        [FromQuery] GetCategoriesQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<CategoryDto>>.Ok(result));
    }

    [HttpPost]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Create(
        [FromBody] CreateCategoryCommand command,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return CreatedAtAction(
            nameof(Get),
            ApiResponse<CategoryDto>.Ok(
                result.Value ?? throw new InvalidOperationException("Category creation returned no result.")));
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Update(
        Guid id,
        [FromBody] UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new UpdateCategoryCommand(id, request.Name, request.Description),
            cancellationToken);
        return Ok(ApiResponse<CategoryDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Category update returned no result.")));
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<ApiResponse<CategoryDto>>> Deactivate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeactivateCategoryCommand(id), cancellationToken);
        return Ok(ApiResponse<CategoryDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Category deactivation returned no result.")));
    }
}

public sealed record UpdateCategoryRequest(string Name, string? Description);
