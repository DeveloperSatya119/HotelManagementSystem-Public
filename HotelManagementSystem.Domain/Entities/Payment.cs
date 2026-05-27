namespace HotelManagementSystem.Domain.Entities;

public class Payment
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMode { get; set; } = "Cash";
    public DateTime PaidAt { get; set; } = DateTime.UtcNow;

    public Booking? Booking { get; set; }
}
