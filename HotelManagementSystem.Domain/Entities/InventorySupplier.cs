namespace HotelManagementSystem.Domain.Entities;

public sealed class InventorySupplier
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ContactNumber { get; set; } = string.Empty;
    public string PaymentTerms { get; set; } = string.Empty;
    public bool IsPreferred { get; set; }
    public bool IsActive { get; set; } = true;
}
