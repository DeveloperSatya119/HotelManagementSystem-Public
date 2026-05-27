using HotelManagementSystem.Domain.Enums;

namespace HotelManagementSystem.Domain.Entities;

public class Room
{
    public int Id { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public decimal RatePerNight { get; set; }
    public int MaxOccupancy { get; set; } = 2;
    public string BedType { get; set; } = string.Empty;
    public string? DoorLockCode { get; set; }
    public string? Description { get; set; }
    public RoomStatus Status { get; set; } = RoomStatus.Available;
    public int RoomTypeId { get; set; }

    public RoomType? RoomType { get; set; }
}
