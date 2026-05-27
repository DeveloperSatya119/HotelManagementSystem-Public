using FluentValidation;
using HotelManagementSystem.Web.ViewModels;

namespace HotelManagementSystem.Web.Validators;

public sealed class BookingFormViewModelValidator : AbstractValidator<BookingFormViewModel>
{
    public BookingFormViewModelValidator()
    {
        RuleFor(booking => booking.RoomId).GreaterThan(0);
        RuleFor(booking => booking.Guests).Must(guests => guests.Any(guest => guest.ExistingCustomerId is > 0 || !string.IsNullOrWhiteSpace(guest.FullName)))
            .WithMessage("At least one guest is required.");
        RuleFor(booking => booking.CheckOutDate)
            .GreaterThan(booking => booking.CheckInDate)
            .WithMessage("Check-out date must be after check-in date.");
        RuleFor(booking => booking.AdvanceAmount).GreaterThanOrEqualTo(0);
    }
}
