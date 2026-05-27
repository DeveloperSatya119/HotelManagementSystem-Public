namespace HotelManagementSystem.Application.DTOs;

public sealed class DashboardSummaryDto
{
    public int TotalRooms { get; init; }
    public int AvailableRooms { get; init; }
    public int OccupiedRooms { get; init; }
    public int MaintenanceRooms { get; init; }
    public decimal TodayRevenue { get; init; }
    public int PendingCheckOuts { get; init; }
}
