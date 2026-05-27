namespace HotelManagementSystem.Domain.Entities;

public class BookingGuest
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public int CustomerId { get; set; }
    public bool IsPrimary { get; set; }
    public string? RelationshipToPrimary { get; set; }

    public Booking? Booking { get; set; }
    public Customer? Customer { get; set; }
}
