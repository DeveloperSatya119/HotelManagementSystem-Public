namespace HotelManagementSystem.Domain.Entities;

public class CheckOut
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public DateTime CheckedOutAt { get; set; } = DateTime.UtcNow;
    public decimal FinalAmount { get; set; }
    public string? Notes { get; set; }

    public Booking? Booking { get; set; }
}
