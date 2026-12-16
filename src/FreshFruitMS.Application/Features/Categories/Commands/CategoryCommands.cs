using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Categories.DTOs;
using MediatR;

namespace FreshFruitMS.Application.Features.Categories.Commands;

public sealed record CreateCategoryCommand(string Name, string? Description)
    : IRequest<Result<CategoryDto>>;

public sealed record UpdateCategoryCommand(Guid Id, string Name, string? Description)
    : IRequest<Result<CategoryDto>>;

public sealed record DeactivateCategoryCommand(Guid Id)
    : IRequest<Result<CategoryDto>>;
