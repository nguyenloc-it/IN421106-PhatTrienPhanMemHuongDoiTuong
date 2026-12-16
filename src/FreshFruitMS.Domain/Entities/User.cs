using FreshFruitMS.Domain.Common;
using FreshFruitMS.Domain.Enums;

namespace FreshFruitMS.Domain.Entities;

public class User : BaseEntity
{
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }

    public ICollection<InventoryVoucher> CreatedVouchers { get; set; } = new List<InventoryVoucher>();
    public ICollection<InventoryVoucher> ApprovedVouchers { get; set; } = new List<InventoryVoucher>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<ReturnRequest> RequestedReturns { get; set; } = new List<ReturnRequest>();
    public ICollection<ReturnRequest> ReviewedReturns { get; set; } = new List<ReturnRequest>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}
