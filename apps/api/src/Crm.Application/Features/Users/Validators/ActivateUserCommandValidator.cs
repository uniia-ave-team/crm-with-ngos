using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for <see cref="ActivateUserCommand"/>.
/// </summary>
public sealed class ActivateUserCommandValidator : AbstractValidator<ActivateUserCommand>
{
    public ActivateUserCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationUserIdRequired);
    }
}
