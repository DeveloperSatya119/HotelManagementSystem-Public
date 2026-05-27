namespace HotelManagementSystem.Domain.Entities;

public sealed class InventoryItem
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public InventoryCategory? Category { get; set; }
    public string Unit { get; set; } = string.Empty;
    public decimal OpeningStock { get; set; }
    public decimal ReorderLevel { get; set; }
    public decimal UnitCost { get; set; }
    public bool IsActive { get; set; } = true;
}
