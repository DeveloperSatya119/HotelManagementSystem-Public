using HotelManagementSystem.Domain.Enums;

namespace HotelManagementSystem.Application.DTOs;

public sealed class RoomDto
{
    public int Id { get; init; }
    public string RoomNumber { get; init; } = string.Empty;
    public string RoomTypeName { get; init; } = string.Empty;
    public int Floor { get; init; }
    public decimal RatePerNight { get; init; }
    public RoomStatus Status { get; init; }
}
