using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Commands;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for the <see cref="AuthenticateUserCommand"/>.
/// </summary>
public sealed class AuthenticateUserCommandValidator : AbstractValidator<AuthenticateUserCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AuthenticateUserCommandValidator"/> class.
    /// </summary>
    public AuthenticateUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationEmailRequired)
            .EmailAddress().WithLocalizedMessage(ErrorCodes.ValidationEmailInvalid)
            .MaximumLength(AuthUserValidationConstants.MaxEmailLength)
            .WithLocalizedMessage(ErrorCodes.ValidationEmailMaxLength, AuthUserValidationConstants.MaxEmailLength);

        RuleFor(x => x.Password)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationPasswordRequired);
    }
}
