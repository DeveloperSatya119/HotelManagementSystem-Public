namespace HotelManagementSystem.Domain.Entities;

public class BusinessDay
{
    public int Id { get; set; }
    public DateOnly BusinessDate { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.Now;
    public DateTime? ClosedAt { get; set; }
    public string StartedBy { get; set; } = string.Empty;
    public string? ClosedBy { get; set; }
    public bool IsClosed { get; set; }
}
