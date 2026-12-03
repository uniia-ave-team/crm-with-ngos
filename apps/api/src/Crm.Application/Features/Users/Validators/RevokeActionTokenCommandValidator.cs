using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for the <see cref="RevokeActionTokenCommand"/>.
/// </summary>
public sealed class RevokeActionTokenCommandValidator : AbstractValidator<RevokeActionTokenCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RevokeActionTokenCommandValidator"/> class.
    /// </summary>
    public RevokeActionTokenCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationActionTokenIdRequired);

        RuleFor(x => x.Type)
            .IsInEnum().WithLocalizedMessage(ErrorCodes.ValidationInvalidActionTokenType);
    }
}
