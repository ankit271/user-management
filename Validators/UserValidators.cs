using FluentValidation;
using UserManagementApi.DTOs;

namespace UserManagementApi.Validators;

/// <summary>
/// Shared validation rules for create and update user requests.
/// </summary>
public abstract class BaseUserRequestValidator<T> : AbstractValidator<T> where T : IUserRequest
{
    protected BaseUserRequestValidator()
    {
        RuleFor(x => x.UserName)
            .NotEmpty().WithMessage("user_name is required.")
            .MaximumLength(100).WithMessage("user_name must not exceed 100 characters.")
            .Matches(@"^[a-zA-Z0-9._-]+$").WithMessage("user_name may only contain letters, numbers, '.', '_', or '-'.");

        RuleFor(x => x.EmailId)
            .NotEmpty().WithMessage("email_id is required.")
            .MaximumLength(255).WithMessage("email_id must not exceed 255 characters.")
            .EmailAddress().WithMessage("email_id must be a valid email address.");

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("firstname is required.")
            .MaximumLength(100).WithMessage("firstname must not exceed 100 characters.");

        RuleFor(x => x.LastName)
            .MaximumLength(100).WithMessage("lastname must not exceed 100 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.LastName));

        RuleFor(x => x.Designation)
            .MaximumLength(150).WithMessage("designation must not exceed 150 characters.")
            .When(x => !string.IsNullOrWhiteSpace(x.Designation));

        RuleFor(x => x)
            .Must(HasAtLeastOneRole)
            .WithName("role")
            .WithMessage("User must select at least one role (is_business_owner, is_business_approver, is_admin, or is_guest_user).");
    }

    private static bool HasAtLeastOneRole(T request) =>
        request.IsBusinessOwner ||
        request.IsBusinessApprover ||
        request.IsAdmin ||
        request.IsGuestUser;
}

/// <summary>
/// Validates incoming create user payloads.
/// </summary>
public sealed class CreateUserRequestValidator : BaseUserRequestValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.CreatedBy)
            .NotEmpty().WithMessage("created_by is required.")
            .MaximumLength(100).WithMessage("created_by must not exceed 100 characters.");
    }
}

/// <summary>
/// Validates incoming update user payloads.
/// </summary>
public sealed class UpdateUserRequestValidator : BaseUserRequestValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.UpdatedBy)
            .NotEmpty().WithMessage("updated_by is required.")
            .MaximumLength(100).WithMessage("updated_by must not exceed 100 characters.");
    }
}
