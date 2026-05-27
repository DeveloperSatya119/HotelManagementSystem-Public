using HotelManagementSystem.Application.DTOs;
using HotelManagementSystem.Application.Interfaces;
using HotelManagementSystem.Domain.Enums;

namespace HotelManagementSystem.Application.Services;

public sealed class DashboardService(IRoomRepository roomRepository) : IDashboardService
{
    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        return new DashboardSummaryDto
        {
            TotalRooms = await roomRepository.CountAsync(cancellationToken),
            AvailableRooms = await roomRepository.CountByStatusAsync(RoomStatus.Available, cancellationToken),
            OccupiedRooms = await roomRepository.CountByStatusAsync(RoomStatus.Occupied, cancellationToken),
            MaintenanceRooms = await roomRepository.CountByStatusAsync(RoomStatus.Maintenance, cancellationToken),
            TodayRevenue = 0,
            PendingCheckOuts = 0
        };
    }
}
