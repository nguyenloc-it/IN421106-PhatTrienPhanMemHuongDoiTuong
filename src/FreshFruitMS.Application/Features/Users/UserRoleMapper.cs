using FreshFruitMS.Domain.Enums;

namespace FreshFruitMS.Application.Features.Users;

internal static class UserRoleMapper
{
    public static bool IsSupported(string? role) =>
        role is not null &&
        (role.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
         role.Equals("Cashier", StringComparison.OrdinalIgnoreCase) ||
         role.Equals("Warehouse", StringComparison.OrdinalIgnoreCase));

    public static UserRole Parse(string role) =>
        role.Trim().ToLowerInvariant() switch
        {
            "admin" => UserRole.Admin,
            "cashier" => UserRole.Cashier,
            "warehouse" => UserRole.WarehouseStaff,
            _ => throw new ArgumentOutOfRangeException(nameof(role), "Unsupported user role.")
        };
}
