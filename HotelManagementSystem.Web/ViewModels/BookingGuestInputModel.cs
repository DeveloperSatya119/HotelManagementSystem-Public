namespace HotelManagementSystem.Web.ViewModels;

public sealed class BookingGuestInputModel
{
    public int? ExistingCustomerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    public int? Age { get; set; }
    public string? IdProofType { get; set; }
    public string? IdProofNumber { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? RelationshipToPrimary { get; set; }
}
