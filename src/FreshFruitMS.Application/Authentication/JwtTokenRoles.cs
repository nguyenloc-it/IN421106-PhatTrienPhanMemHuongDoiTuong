using FreshFruitMS.Domain.Enums;

namespace FreshFruitMS.Application.Authentication;

public static class JwtTokenRoles
{
    public static string GetRoleName(UserRole role) =>
        role == UserRole.WarehouseStaff ? "Warehouse" : role.ToString();
}
