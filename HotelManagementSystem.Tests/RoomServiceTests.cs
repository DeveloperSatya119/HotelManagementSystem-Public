using HotelManagementSystem.Application.DTOs;
using HotelManagementSystem.Application.Services;
using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Domain.Enums;

namespace HotelManagementSystem.Tests;

[TestClass]
public sealed class RoomServiceTests
{
    [TestMethod]
    public async Task GetRoomsAsync_ReturnsRoomsOrderedByRoomNumber()
    {
        var repository = new TestRoomRepository(
        [
            new Room
            {
                Id = 2,
                RoomNumber = "202",
                Floor = 2,
                RatePerNight = 2200,
                Status = RoomStatus.Occupied,
                RoomType = new RoomType { Name = "Deluxe" }
            },
            new Room
            {
                Id = 1,
                RoomNumber = "101",
                Floor = 1,
                RatePerNight = 1500,
                Status = RoomStatus.Available,
                RoomType = new RoomType { Name = "Standard" }
            }
        ]);
        var service = new RoomService(repository);

        var rooms = await service.GetRoomsAsync();

        Assert.AreEqual(2, rooms.Count);
        Assert.AreEqual(1, rooms[0].Id);
        Assert.AreEqual("101", rooms[0].RoomNumber);
        Assert.AreEqual("Standard", rooms[0].RoomTypeName);
        Assert.AreEqual(RoomStatus.Available, rooms[0].Status);
        Assert.AreEqual(2, rooms[1].Id);
        Assert.AreEqual("202", rooms[1].RoomNumber);
        Assert.AreEqual("Deluxe", rooms[1].RoomTypeName);
        Assert.AreEqual(RoomStatus.Occupied, rooms[1].Status);
    }

    [TestMethod]
    public async Task GetRoomsAsync_UsesUnassignedRoomTypeName_WhenRoomTypeIsMissing()
    {
        var repository = new TestRoomRepository(
        [
            new Room { RoomNumber = "101", RoomType = null }
        ]);
        var service = new RoomService(repository);

        var rooms = await service.GetRoomsAsync();

        Assert.AreEqual("Unassigned", rooms.Single().RoomTypeName);
    }

    [TestMethod]
    public async Task CreateRoomAsync_AddsTrimmedRoom_WhenInputIsValid()
    {
        var repository = new TestRoomRepository();
        var service = new RoomService(repository);
        var room = new CreateRoomDto
        {
            RoomNumber = " 301 ",
            RoomTypeId = 4,
            Floor = 3,
            RatePerNight = 3000,
            Status = RoomStatus.Cleaning
        };

        await service.CreateRoomAsync(room);

        var addedRoom = repository.AddedRooms.Single();
        Assert.AreEqual("301", addedRoom.RoomNumber);
        Assert.AreEqual(4, addedRoom.RoomTypeId);
        Assert.AreEqual(3, addedRoom.Floor);
        Assert.AreEqual(3000, addedRoom.RatePerNight);
        Assert.AreEqual(RoomStatus.Cleaning, addedRoom.Status);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("   ")]
    public async Task CreateRoomAsync_Throws_WhenRoomNumberIsMissing(string roomNumber)
    {
        var service = new RoomService(new TestRoomRepository());
        var room = new CreateRoomDto
        {
            RoomNumber = roomNumber,
            RoomTypeId = 1,
            RatePerNight = 1000
        };

        var exception = await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.CreateRoomAsync(room));
        Assert.AreEqual("room", exception.ParamName);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public async Task CreateRoomAsync_Throws_WhenRateIsNotPositive(int ratePerNight)
    {
        var service = new RoomService(new TestRoomRepository());
        var room = new CreateRoomDto
        {
            RoomNumber = "101",
            RoomTypeId = 1,
            RatePerNight = ratePerNight
        };

        var exception = await Assert.ThrowsExactlyAsync<ArgumentException>(() => service.CreateRoomAsync(room));
        Assert.AreEqual("room", exception.ParamName);
    }
}
