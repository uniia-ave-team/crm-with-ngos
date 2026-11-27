using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Commands;
using Crm.Application.Interfaces;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for the <see cref="CreateUserCommand"/>.
/// Validates user personal details, email format, and enforces configured password complexity policies.
/// </summary>
public sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateUserCommandValidator"/> class.
    /// </summary>
    /// <param name="optionService">The service used to retrieve application configuration options and password requirements.</param>
    public CreateUserCommandValidator(IOptionService optionService)
    {
        var options = optionService.GetIdentityOptions();

        RuleFor(x => x.FirstName)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationFirstNameRequired)
            .MaximumLength(UserValidationConstants.MaxFirstNameLength)
            .WithLocalizedMessage(ErrorCodes.ValidationFirstNameMaxLength, UserValidationConstants.MaxFirstNameLength);

        RuleFor(x => x.LastName)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationLastNameRequired)
            .MaximumLength(UserValidationConstants.MaxLastNameLength)
            .WithLocalizedMessage(ErrorCodes.ValidationLastNameMaxLength, UserValidationConstants.MaxLastNameLength);

        RuleFor(x => x.Patronymic)
            .MaximumLength(UserValidationConstants.MaxPatronymicLength)
            .WithLocalizedMessage(ErrorCodes.ValidationPatronymicMaxLength, UserValidationConstants.MaxPatronymicLength)
            .When(x => !string.IsNullOrEmpty(x.Patronymic));

        RuleFor(x => x.Email)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationEmailRequired)
            .EmailAddress().WithLocalizedMessage(ErrorCodes.ValidationEmailInvalid)
            .MaximumLength(AuthUserValidationConstants.MaxEmailLength)
            .WithLocalizedMessage(ErrorCodes.ValidationEmailMaxLength, AuthUserValidationConstants.MaxEmailLength);

        RuleFor(x => x.Password)
            .ApplyPasswordRules(options);

        RuleFor(x => x.ConfirmPassword)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationConfirmPasswordRequired)
            .Equal(x => x.Password).WithLocalizedMessage(ErrorCodes.ValidationPasswordsDoNotMatch);
    }
}
