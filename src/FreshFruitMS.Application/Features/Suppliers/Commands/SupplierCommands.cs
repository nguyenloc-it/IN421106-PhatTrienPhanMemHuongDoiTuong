using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Suppliers.DTOs;
using MediatR;

namespace FreshFruitMS.Application.Features.Suppliers.Commands;

public sealed record CreateSupplierCommand(
    string Name,
    string? ContactName,
    string? Phone,
    string? Email,
    string? Address) : IRequest<Result<SupplierDto>>;

public sealed record UpdateSupplierCommand(
    Guid Id,
    string Name,
    string? ContactName,
    string? Phone,
    string? Email,
    string? Address) : IRequest<Result<SupplierDto>>;

public sealed record DeactivateSupplierCommand(Guid Id) : IRequest<Result<SupplierDto>>;
