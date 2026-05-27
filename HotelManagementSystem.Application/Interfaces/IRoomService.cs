using HotelManagementSystem.Application.DTOs;

namespace HotelManagementSystem.Application.Interfaces;

public interface IRoomService
{
    Task<IReadOnlyList<RoomDto>> GetRoomsAsync(CancellationToken cancellationToken = default);
    Task CreateRoomAsync(CreateRoomDto room, CancellationToken cancellationToken = default);
}
