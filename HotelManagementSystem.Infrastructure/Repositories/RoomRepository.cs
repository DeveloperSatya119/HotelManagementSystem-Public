using HotelManagementSystem.Application.Interfaces;
using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Domain.Enums;
using HotelManagementSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Infrastructure.Repositories;

public sealed class RoomRepository(HotelDbContext context) : IRoomRepository
{
    public async Task<IReadOnlyList<Room>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await context.Rooms
            .AsNoTracking()
            .Include(room => room.RoomType)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        return context.Rooms.CountAsync(cancellationToken);
    }

    public Task<int> CountByStatusAsync(RoomStatus status, CancellationToken cancellationToken = default)
    {
        return context.Rooms.CountAsync(room => room.Status == status, cancellationToken);
    }

    public async Task AddAsync(Room room, CancellationToken cancellationToken = default)
    {
        context.Rooms.Add(room);
        await context.SaveChangesAsync(cancellationToken);
    }
}
