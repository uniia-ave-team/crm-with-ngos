using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Commands;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for the <see cref="InviteUserCommand"/>.
/// </summary>
public sealed class InviteUserCommandValidator : AbstractValidator<InviteUserCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="InviteUserCommandValidator"/> class.
    /// </summary>
    public InviteUserCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationEmailRequired)
            .EmailAddress().WithLocalizedMessage(ErrorCodes.ValidationEmailInvalid)
            .MaximumLength(AuthUserValidationConstants.MaxEmailLength)
            .WithLocalizedMessage(ErrorCodes.ValidationEmailMaxLength, AuthUserValidationConstants.MaxEmailLength);

        RuleFor(x => x.RoleIds)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationAtLeastOneRoleIdRequired);

        RuleForEach(x => x.RoleIds)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationRoleIdRequired)
            .When(x => x.RoleIds is not null);
    }
}
