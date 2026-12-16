using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Users.Commands;
using FreshFruitMS.Application.Features.Users.DTOs;
using FreshFruitMS.Application.Features.Users.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FreshFruitMS.Api.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize(Policy = "AdminOnly")]
public sealed class UsersController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<UserDto>>>> Get(
        [FromQuery] GetUsersQuery query,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return Ok(ApiResponse<PagedResult<UserDto>>.Ok(result));
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponse<UserDto>>> Create(
        [FromBody] CreateUserCommand command,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return Ok(ApiResponse<UserDto>.Ok(
            result.Value ?? throw new InvalidOperationException("User creation returned no result.")));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ApiResponse<UserDto>>> Update(
        Guid id,
        [FromBody] UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new UpdateUserCommand(
                id,
                request.FullName,
                request.Role,
                request.Phone,
                request.Email,
                request.IsActive),
            cancellationToken);
        return Ok(ApiResponse<UserDto>.Ok(
            result.Value ?? throw new InvalidOperationException("User update returned no result.")));
    }

    [HttpPut("{id:guid}/password")]
    public async Task<ActionResult<ApiResponse<UserDto>>> ResetPassword(
        Guid id,
        [FromBody] ResetUserPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new ResetUserPasswordCommand(id, request.Password),
            cancellationToken);
        return Ok(ApiResponse<UserDto>.Ok(
            result.Value ?? throw new InvalidOperationException("Password reset returned no result.")));
    }
}

public sealed record UpdateUserRequest(
    string FullName,
    string Role,
    string? Phone,
    string? Email,
    bool IsActive);

public sealed record ResetUserPasswordRequest(string Password);
