using FluentValidation;
using HotelManagementSystem.Web.ViewModels;

namespace HotelManagementSystem.Web.Validators;

public sealed class RoomFormViewModelValidator : AbstractValidator<RoomFormViewModel>
{
    public RoomFormViewModelValidator()
    {
        RuleFor(room => room.RoomNumber).NotEmpty().MaximumLength(20);
        RuleFor(room => room.RoomTypeId).GreaterThan(0);
        RuleFor(room => room.Floor).InclusiveBetween(0, 200);
        RuleFor(room => room.RatePerNight).GreaterThan(0);
        RuleFor(room => room.MaxOccupancy).InclusiveBetween(1, 20);
        RuleFor(room => room.BedType).MaximumLength(80);
        RuleFor(room => room.DoorLockCode).MaximumLength(80);
        RuleFor(room => room.Description).MaximumLength(500);
    }
}
