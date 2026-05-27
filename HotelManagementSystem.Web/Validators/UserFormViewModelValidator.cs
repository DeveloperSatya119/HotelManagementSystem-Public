using FluentValidation;
using HotelManagementSystem.Web.Infrastructure;
using HotelManagementSystem.Web.ViewModels;

namespace HotelManagementSystem.Web.Validators;

public sealed class UserFormViewModelValidator : AbstractValidator<UserFormViewModel>
{
    public UserFormViewModelValidator()
    {
        RuleFor(user => user.UserName).NotEmpty().MaximumLength(100);
        RuleFor(user => user.FullName).NotEmpty().MaximumLength(150);
        RuleFor(user => user.Email)
            .MaximumLength(120)
            .EmailAddress()
            .When(user => !string.IsNullOrWhiteSpace(user.Email));
        RuleFor(user => user.Role).NotEmpty();
        RuleFor(user => user.Password)
            .NotEmpty()
            .When(user => user.Id == 0);
        RuleFor(user => user.Password)
            .MinimumLength(8)
            .When(user => user.Id == 0 || !string.IsNullOrWhiteSpace(user.Password));
        RuleFor(user => user.Password)
            .Must(password => string.IsNullOrWhiteSpace(password) || PasswordPolicy.IsValid(password))
            .WithMessage(PasswordPolicy.Description);
    }
}
