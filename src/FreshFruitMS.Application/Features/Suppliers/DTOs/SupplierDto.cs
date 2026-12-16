namespace FreshFruitMS.Application.Features.Suppliers.DTOs;

public sealed record SupplierDto(
    Guid Id,
    string Name,
    string? ContactName,
    string? Phone,
    string? Email,
    string? Address,
    bool IsActive,
    int ReceiptCount,
    DateTime CreatedAt);
