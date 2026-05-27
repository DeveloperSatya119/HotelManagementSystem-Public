namespace HotelManagementSystem.Domain.Entities;

public class Invoice
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal RestaurantAmount { get; set; }
    public decimal AmenitiesAmount { get; set; }
    public string PaymentMode { get; set; } = "Card";
    public bool IsBillingDone { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

    public Booking? Booking { get; set; }
    public ICollection<InvoiceLineItem> LineItems { get; set; } = [];
}
