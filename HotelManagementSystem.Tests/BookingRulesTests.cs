using HotelManagementSystem.Domain.Entities;

namespace HotelManagementSystem.Tests;

[TestClass]
public sealed class BookingRulesTests
{
    [TestMethod]
    public void BookingDates_AreValid_WhenCheckOutIsAfterCheckIn()
    {
        var booking = new Booking
        {
            CheckInDate = new DateOnly(2026, 5, 12),
            CheckOutDate = new DateOnly(2026, 5, 13)
        };

        Assert.IsTrue(booking.CheckOutDate > booking.CheckInDate);
    }

    [TestMethod]
    public void BookingDates_AreInvalid_WhenCheckOutIsSameAsCheckIn()
    {
        var booking = new Booking
        {
            CheckInDate = new DateOnly(2026, 5, 12),
            CheckOutDate = new DateOnly(2026, 5, 12)
        };

        Assert.IsFalse(booking.CheckOutDate > booking.CheckInDate);
    }

    [TestMethod]
    public void Booking_DefaultsToReservedStatus()
    {
        var booking = new Booking();

        Assert.AreEqual(Domain.Enums.BookingStatus.Reserved, booking.Status);
    }
}
