using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Domain.Enums;
using HotelManagementSystem.Web.Controllers;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Tests;

[TestClass]
public sealed class StayControllerTests
{
    [TestMethod]
    public async Task CheckIn_ChangesBookingAndRoomStatus_AndCreatesCheckIn()
    {
        await using var context = TestDbContextFactory.Create();
        var room = new Room { Id = 1, RoomNumber = "101", Status = RoomStatus.Available };
        var booking = new Booking
        {
            Id = 10,
            RoomId = room.Id,
            Room = room,
            Status = BookingStatus.Reserved
        };
        context.Rooms.Add(room);
        context.Bookings.Add(booking);
        await context.SaveChangesAsync();
        var controller = new StayController(context);

        await controller.CheckIn(booking.Id);

        var savedBooking = await context.Bookings.Include(item => item.Room).SingleAsync(item => item.Id == booking.Id);
        Assert.AreEqual(BookingStatus.CheckedIn, savedBooking.Status);
        Assert.AreEqual(RoomStatus.Occupied, savedBooking.Room!.Status);
        Assert.IsTrue(await context.CheckIns.AnyAsync(item => item.BookingId == booking.Id));
    }
}
