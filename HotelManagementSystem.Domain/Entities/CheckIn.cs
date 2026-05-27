namespace HotelManagementSystem.Domain.Entities;

public class CheckIn
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public DateTime CheckedInAt { get; set; } = DateTime.UtcNow;
    public string? Notes { get; set; }

    public Booking? Booking { get; set; }
}
