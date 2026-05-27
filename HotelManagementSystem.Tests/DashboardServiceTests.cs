using HotelManagementSystem.Application.Services;
using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Domain.Enums;

namespace HotelManagementSystem.Tests;

[TestClass]
public sealed class DashboardServiceTests
{
    [TestMethod]
    public async Task GetSummaryAsync_ReturnsRoomCountsByStatus()
    {
        var repository = new TestRoomRepository(
        [
            new Room { Status = RoomStatus.Available },
            new Room { Status = RoomStatus.Available },
            new Room { Status = RoomStatus.Occupied },
            new Room { Status = RoomStatus.Maintenance },
            new Room { Status = RoomStatus.Cleaning }
        ]);
        var service = new DashboardService(repository);

        var summary = await service.GetSummaryAsync();

        Assert.AreEqual(5, summary.TotalRooms);
        Assert.AreEqual(2, summary.AvailableRooms);
        Assert.AreEqual(1, summary.OccupiedRooms);
        Assert.AreEqual(1, summary.MaintenanceRooms);
        Assert.AreEqual(0, summary.TodayRevenue);
        Assert.AreEqual(0, summary.PendingCheckOuts);
    }
}
