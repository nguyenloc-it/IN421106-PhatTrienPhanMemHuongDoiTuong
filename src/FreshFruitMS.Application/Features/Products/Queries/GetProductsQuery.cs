using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Products.DTOs;
using MediatR;

namespace FreshFruitMS.Application.Features.Products.Queries;

public sealed record GetProductsQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Search = null,
    Guid? CategoryId = null,
    bool? IsActive = null,
    string SortBy = "productName",
    string SortDirection = "asc") : IRequest<PagedResult<ProductDto>>;
