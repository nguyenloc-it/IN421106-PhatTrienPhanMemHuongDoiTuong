using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Suppliers.DTOs;
using MediatR;

namespace FreshFruitMS.Application.Features.Suppliers.Queries;

public sealed record GetSuppliersQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Search = null,
    bool? IsActive = null,
    string SortBy = "name",
    string SortDirection = "asc") : IRequest<PagedResult<SupplierDto>>;
