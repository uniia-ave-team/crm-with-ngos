using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for the <see cref="RefreshTokensCommand"/>.
/// </summary>
public sealed class RefreshTokensCommandValidator : AbstractValidator<RefreshTokensCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RefreshTokensCommandValidator"/> class.
    /// </summary>
    public RefreshTokensCommandValidator()
    {
        RuleFor(x => x.AccessToken)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationAccessTokenRequired);

        RuleFor(x => x.RefreshToken)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationRefreshTokenRequired);
    }
}
