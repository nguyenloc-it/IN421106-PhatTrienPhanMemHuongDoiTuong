namespace FreshFruitMS.Application.Features.Inventory.DTOs;

public sealed record BatchDto(
    Guid Id,
    string BatchCode,
    Guid ProductId,
    string SkuCode,
    string ProductName,
    DateOnly MfgDate,
    DateOnly ExpDate,
    decimal CostPrice,
    decimal InitialQty,
    decimal AvailableQty,
    decimal ReservedQty,
    string Status);
