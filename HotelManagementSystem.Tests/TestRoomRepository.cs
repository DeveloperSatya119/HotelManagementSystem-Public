using HotelManagementSystem.Application.Interfaces;
using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Domain.Enums;

namespace HotelManagementSystem.Tests;

internal sealed class TestRoomRepository(IEnumerable<Room>? rooms = null) : IRoomRepository
{
    private readonly List<Room> _rooms = rooms?.ToList() ?? [];

    public IReadOnlyList<Room> AddedRooms => _rooms;

    public Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult<IReadOnlyList<Room>>(_rooms);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_rooms.Count);
    }

    public Task<int> CountByStatusAsync(RoomStatus status, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_rooms.Count(room => room.Status == status));
    }

    public Task AddAsync(Room room, CancellationToken cancellationToken = default)
    {
        _rooms.Add(room);
        return Task.CompletedTask;
    }
}
