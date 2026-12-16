namespace FreshFruitMS.Application.Features.Products.DTOs;

public sealed record ProductDto(
    Guid Id,
    string SkuCode,
    string ProductName,
    Guid CategoryId,
    string CategoryName,
    string UnitOfMeasure,
    decimal RetailPrice,
    decimal? WholesalePrice,
    decimal? PromoPrice,
    decimal MinStock,
    decimal AvailableStock,
    bool IsActive,
    DateTime CreatedAt);
