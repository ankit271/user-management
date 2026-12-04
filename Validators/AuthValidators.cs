using FluentValidation;
using UserManagementApi.DTOs;

namespace UserManagementApi.Validators;

/// <summary>
/// Validates incoming token login payloads.
/// </summary>
public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.UserName)
            .NotEmpty().WithMessage("user_name is required.")
            .MaximumLength(100).WithMessage("user_name must not exceed 100 characters.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("password is required.");
    }
}
