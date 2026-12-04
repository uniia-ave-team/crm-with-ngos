using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Commands;
using Crm.Application.Interfaces;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for the <see cref="CompleteRegistrationCommand"/>.
/// Validates user profile fields, invitation token presence, and enforces configured password complexity policies.
/// </summary>
public sealed class CompleteRegistrationCommandValidator : AbstractValidator<CompleteRegistrationCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CompleteRegistrationCommandValidator"/> class.
    /// </summary>
    /// <param name="optionService">The service used to retrieve application configuration options and password requirements.</param>
    public CompleteRegistrationCommandValidator(IOptionService optionService)
    {
        var options = optionService.GetIdentityOptions();

        RuleFor(x => x.Token)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationRegistrationTokenRequired);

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

        RuleFor(x => x.Password)
            .ApplyPasswordRules(options);

        RuleFor(x => x.ConfirmPassword)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationConfirmPasswordRequired)
            .Equal(x => x.Password).WithLocalizedMessage(ErrorCodes.ValidationPasswordsDoNotMatch);
    }
}
