using HotelManagementSystem.Domain.Enums;

namespace HotelManagementSystem.Domain.Entities;

public class Booking
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int RoomId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly CheckOutDate { get; set; }
    public decimal AdvanceAmount { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Reserved;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Customer? Customer { get; set; }
    public Room? Room { get; set; }
    public ICollection<BookingGuest> Guests { get; set; } = [];
}
