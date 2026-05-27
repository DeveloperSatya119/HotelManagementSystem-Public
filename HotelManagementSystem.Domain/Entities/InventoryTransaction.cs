namespace HotelManagementSystem.Domain.Entities;

public sealed class InventoryTransaction
{
    public int Id { get; set; }
    public int InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }
    public int? InventorySupplierId { get; set; }
    public InventorySupplier? InventorySupplier { get; set; }
    public string TransactionType { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string PerformedBy { get; set; } = string.Empty;
    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
    public string Notes { get; set; } = string.Empty;
}
