using HotelManagementSystem.Domain.Enums;

namespace HotelManagementSystem.Application.DTOs;

public sealed class CreateRoomDto
{
    public string RoomNumber { get; set; } = string.Empty;
    public int RoomTypeId { get; set; }
    public int Floor { get; set; }
    public decimal RatePerNight { get; set; }
    public RoomStatus Status { get; set; } = RoomStatus.Available;
}
