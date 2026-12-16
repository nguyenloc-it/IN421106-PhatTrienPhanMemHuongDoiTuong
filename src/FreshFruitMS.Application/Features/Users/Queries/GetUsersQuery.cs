using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Users.DTOs;
using MediatR;

namespace FreshFruitMS.Application.Features.Users.Queries;

public sealed record GetUsersQuery(
    int PageNumber = 1,
    int PageSize = 20,
    string? Search = null,
    string? Role = null,
    bool? IsActive = null,
    string SortBy = "username",
    string SortDirection = "asc") : IRequest<PagedResult<UserDto>>;
