namespace HotelManagementSystem.Domain.Entities;

public sealed class InventoryPurchaseOrder
{
    public int Id { get; set; }
    public string PurchaseOrderNumber { get; set; } = string.Empty;
    public int InventorySupplierId { get; set; }
    public InventorySupplier? InventorySupplier { get; set; }
    public int ItemsCount { get; set; }
    public decimal Amount { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime ExpectedDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
