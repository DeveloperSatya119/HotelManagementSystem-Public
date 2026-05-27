using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Domain.Enums;
using HotelManagementSystem.Web.Controllers;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Tests;

[TestClass]
public sealed class BillingControllerTests
{
    [TestMethod]
    public async Task UndoCheckIn_ReturnsError_WhenUserIsNotAdmin()
    {
        await using var context = TestDbContextFactory.Create();
        var booking = new Booking { Id = 10, Status = BookingStatus.CheckedIn };
        context.Bookings.Add(booking);
        await context.SaveChangesAsync();
        var controller = new BillingController(context, new TestWebHostEnvironment());
        controller.UseUser(7, "Receptionist");

        await controller.UndoCheckIn(booking.Id);

        var savedBooking = await context.Bookings.SingleAsync(item => item.Id == booking.Id);
        Assert.AreEqual(BookingStatus.CheckedIn, savedBooking.Status);
        Assert.AreEqual("Only admin users can undo check-in.", controller.TempData["Error"]);
    }

    [TestMethod]
    public async Task UndoCheckIn_Admin_RemovesDraftBillingData_AndResetsBooking()
    {
        await using var context = TestDbContextFactory.Create();
        var room = new Room { Id = 1, RoomNumber = "101", Status = RoomStatus.Occupied };
        var booking = new Booking
        {
            Id = 10,
            RoomId = room.Id,
            Room = room,
            Status = BookingStatus.CheckedIn
        };
        var invoice = new Invoice
        {
            Id = 100,
            BookingId = booking.Id,
            Booking = booking,
            InvoiceNumber = "TEMP-10",
            IsBillingDone = false,
            LineItems =
            [
                new InvoiceLineItem
                {
                    Id = 500,
                    Category = "Restaurant",
                    ItemName = "Tea",
                    Quantity = 1,
                    Price = 20,
                    Amount = 20,
                    ServiceDate = DateOnly.FromDateTime(DateTime.Today)
                }
            ]
        };

        context.Rooms.Add(room);
        context.Bookings.Add(booking);
        context.CheckIns.Add(new CheckIn { Id = 200, BookingId = booking.Id, Booking = booking });
        context.Invoices.Add(invoice);
        await context.SaveChangesAsync();
        var controller = new BillingController(context, new TestWebHostEnvironment());
        controller.UseUser(1, "Admin");

        await controller.UndoCheckIn(booking.Id);

        var savedBooking = await context.Bookings.Include(item => item.Room).SingleAsync(item => item.Id == booking.Id);
        Assert.AreEqual(BookingStatus.Reserved, savedBooking.Status);
        Assert.AreEqual(RoomStatus.Available, savedBooking.Room!.Status);
        Assert.IsFalse(await context.CheckIns.AnyAsync(item => item.BookingId == booking.Id));
        Assert.IsFalse(await context.Invoices.AnyAsync(item => item.BookingId == booking.Id));
        Assert.IsFalse(await context.InvoiceLineItems.AnyAsync());
    }
}
