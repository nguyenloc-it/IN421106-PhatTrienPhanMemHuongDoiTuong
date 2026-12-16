using FreshFruitMS.Domain.Common;

namespace FreshFruitMS.Domain.Entities;

public class Supplier : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<InventoryVoucher> InventoryVouchers { get; set; } = new List<InventoryVoucher>();
}
