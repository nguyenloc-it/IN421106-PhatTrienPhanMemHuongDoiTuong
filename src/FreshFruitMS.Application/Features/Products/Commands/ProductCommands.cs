using FreshFruitMS.Application.Common.Models;
using FreshFruitMS.Application.Features.Products.DTOs;
using MediatR;

namespace FreshFruitMS.Application.Features.Products.Commands;

public sealed record CreateProductCommand(
    string SkuCode,
    string ProductName,
    Guid CategoryId,
    string UnitOfMeasure,
    decimal RetailPrice,
    decimal? WholesalePrice,
    decimal? PromoPrice,
    decimal MinStock) : IRequest<Result<ProductDto>>;

public sealed record UpdateProductCommand(
    Guid Id,
    string ProductName,
    Guid CategoryId,
    string UnitOfMeasure,
    decimal MinStock,
    bool IsActive) : IRequest<Result<ProductDto>>;

public sealed record UpdateProductPriceCommand(
    Guid Id,
    decimal RetailPrice,
    decimal? WholesalePrice,
    decimal? PromoPrice,
    bool ConfirmNegativeMargin) : IRequest<Result<ProductDto>>;

public sealed record DeactivateProductCommand(Guid Id) : IRequest<Result<ProductDto>>;
