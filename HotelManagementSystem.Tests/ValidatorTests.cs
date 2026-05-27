using HotelManagementSystem.Web.Validators;
using HotelManagementSystem.Web.ViewModels;

namespace HotelManagementSystem.Tests;

[TestClass]
public sealed class ValidatorTests
{
    [TestMethod]
    public void BookingFormValidator_AcceptsValidBooking()
    {
        var validator = new BookingFormViewModelValidator();
        var booking = new BookingFormViewModel
        {
            RoomId = 1,
            CheckInDate = new DateOnly(2026, 5, 13),
            CheckOutDate = new DateOnly(2026, 5, 14),
            AdvanceAmount = 500,
            Guests = [new BookingGuestInputModel { FullName = "Asha Mehta" }]
        };

        var result = validator.Validate(booking);

        Assert.IsTrue(result.IsValid);
    }

    [TestMethod]
    public void BookingFormValidator_RejectsBookingWithoutGuest()
    {
        var validator = new BookingFormViewModelValidator();
        var booking = new BookingFormViewModel
        {
            RoomId = 1,
            CheckInDate = new DateOnly(2026, 5, 13),
            CheckOutDate = new DateOnly(2026, 5, 14),
            Guests = []
        };

        var result = validator.Validate(booking);

        Assert.IsTrue(result.Errors.Any(error => error.PropertyName == nameof(BookingFormViewModel.Guests)));
    }

    [TestMethod]
    public void BookingFormValidator_AcceptsExistingCustomerAsGuest()
    {
        var validator = new BookingFormViewModelValidator();
        var booking = new BookingFormViewModel
        {
            RoomId = 1,
            CheckInDate = new DateOnly(2026, 5, 13),
            CheckOutDate = new DateOnly(2026, 5, 14),
            Guests = [new BookingGuestInputModel { ExistingCustomerId = 7 }]
        };

        var result = validator.Validate(booking);

        Assert.IsTrue(result.IsValid);
    }

    [TestMethod]
    public void BookingFormValidator_RejectsCheckoutOnOrBeforeCheckIn()
    {
        var validator = new BookingFormViewModelValidator();
        var booking = new BookingFormViewModel
        {
            RoomId = 1,
            CheckInDate = new DateOnly(2026, 5, 13),
            CheckOutDate = new DateOnly(2026, 5, 13),
            Guests = [new BookingGuestInputModel { FullName = "Asha Mehta" }]
        };

        var result = validator.Validate(booking);

        Assert.IsTrue(result.Errors.Any(error => error.PropertyName == nameof(BookingFormViewModel.CheckOutDate)));
    }

    [TestMethod]
    public void RoomFormValidator_AcceptsValidRoom()
    {
        var validator = new RoomFormViewModelValidator();
        var room = new RoomFormViewModel
        {
            RoomNumber = "101",
            RoomTypeId = 1,
            Floor = 1,
            RatePerNight = 1500
        };

        var result = validator.Validate(room);

        Assert.IsTrue(result.IsValid);
    }

    [TestMethod]
    public void RoomFormValidator_RejectsInvalidRoomValues()
    {
        var validator = new RoomFormViewModelValidator();
        var room = new RoomFormViewModel
        {
            RoomNumber = "",
            RoomTypeId = 0,
            Floor = 201,
            RatePerNight = 0
        };

        var result = validator.Validate(room);

        Assert.IsTrue(result.Errors.Any(error => error.PropertyName == nameof(RoomFormViewModel.RoomNumber)));
        Assert.IsTrue(result.Errors.Any(error => error.PropertyName == nameof(RoomFormViewModel.RoomTypeId)));
        Assert.IsTrue(result.Errors.Any(error => error.PropertyName == nameof(RoomFormViewModel.Floor)));
        Assert.IsTrue(result.Errors.Any(error => error.PropertyName == nameof(RoomFormViewModel.RatePerNight)));
    }

    [TestMethod]
    public void UserFormValidator_AcceptsExistingUserWithoutPassword()
    {
        var validator = new UserFormViewModelValidator();
        var user = new UserFormViewModel
        {
            Id = 10,
            UserName = "reception",
            FullName = "Reception User",
            Role = "Receptionist",
            Password = null
        };

        var result = validator.Validate(user);

        Assert.IsTrue(result.IsValid);
    }

    [TestMethod]
    public void UserFormValidator_RequiresPasswordForNewUser()
    {
        var validator = new UserFormViewModelValidator();
        var user = new UserFormViewModel
        {
            Id = 0,
            UserName = "reception",
            FullName = "Reception User",
            Role = "Receptionist",
            Password = null
        };

        var result = validator.Validate(user);

        Assert.IsTrue(result.Errors.Any(error => error.PropertyName == nameof(UserFormViewModel.Password)));
    }

    [TestMethod]
    public void UserFormValidator_RejectsShortPasswordWhenChangingExistingUserPassword()
    {
        var validator = new UserFormViewModelValidator();
        var user = new UserFormViewModel
        {
            Id = 10,
            UserName = "reception",
            FullName = "Reception User",
            Role = "Receptionist",
            Password = "123"
        };

        var result = validator.Validate(user);

        Assert.IsTrue(result.Errors.Any(error => error.PropertyName == nameof(UserFormViewModel.Password)));
    }
}
