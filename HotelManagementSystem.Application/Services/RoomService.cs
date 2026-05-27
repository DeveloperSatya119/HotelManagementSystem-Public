using HotelManagementSystem.Application.DTOs;
using HotelManagementSystem.Application.Interfaces;
using HotelManagementSystem.Domain.Entities;

namespace HotelManagementSystem.Application.Services;

public sealed class RoomService(IRoomRepository roomRepository) : IRoomService
{
    public async Task<IReadOnlyList<RoomDto>> GetRoomsAsync(CancellationToken cancellationToken = default)
    {
        var rooms = await roomRepository.GetAllAsync(cancellationToken);

        return rooms
            .Select(room => new RoomDto
            {
                Id = room.Id,
                RoomNumber = room.RoomNumber,
                RoomTypeName = room.RoomType?.Name ?? "Unassigned",
                Floor = room.Floor,
                RatePerNight = room.RatePerNight,
                Status = room.Status
            })
            .OrderBy(room => room.RoomNumber)
            .ToList();
    }

    public async Task CreateRoomAsync(CreateRoomDto room, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(room.RoomNumber))
        {
            throw new ArgumentException("Room number is required.", nameof(room));
        }

        if (room.RatePerNight <= 0)
        {
            throw new ArgumentException("Room rate must be greater than zero.", nameof(room));
        }

        await roomRepository.AddAsync(new Room
        {
            RoomNumber = room.RoomNumber.Trim(),
            RoomTypeId = room.RoomTypeId,
            Floor = room.Floor,
            RatePerNight = room.RatePerNight,
            Status = room.Status
        }, cancellationToken);
    }
}
