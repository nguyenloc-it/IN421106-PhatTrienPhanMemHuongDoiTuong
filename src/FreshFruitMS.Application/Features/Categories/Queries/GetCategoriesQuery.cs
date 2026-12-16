using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Categories.DTOs;
using MediatR;

namespace FreshFruitMS.Application.Features.Categories.Queries;

public sealed record GetCategoriesQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Search = null,
    bool? IsActive = null,
    string SortBy = "name",
    string SortDirection = "asc") : IRequest<PagedResult<CategoryDto>>;
