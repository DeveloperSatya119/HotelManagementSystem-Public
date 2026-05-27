namespace HotelManagementSystem.Domain.Entities;

public class Customer
{
    public int Id { get; set; }
    public string? CustomerUniqueId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    public int? Age { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? Nationality { get; set; }
    public string? AlternatePhoneNumber { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactNumber { get; set; }
    public string? GuestType { get; set; }
    public string? CompanyName { get; set; }
    public string? CustomerGst { get; set; }
    public string? IdProofType { get; set; }
    public string? IdProofNumber { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? PhotoPath { get; set; }
    public string? IdProofFilePath { get; set; }
    public string? SignaturePath { get; set; }
    public string? SignatureTypedName { get; set; }
    public string? Preferences { get; set; }
    public string? Notes { get; set; }

    public ICollection<Booking> Bookings { get; set; } = [];
}
