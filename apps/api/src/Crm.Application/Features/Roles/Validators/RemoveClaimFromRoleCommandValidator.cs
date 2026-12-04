using Crm.Application.Common.Validators;
using Crm.Application.Features.Roles.Commands;
using Crm.Domain.Extensions;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Roles.Validators;

/// <summary>
/// Provides validation rules for the <see cref="RemoveClaimFromRoleCommand"/>.
/// </summary>
public sealed class RemoveClaimFromRoleCommandValidator : AbstractValidator<RemoveClaimFromRoleCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RemoveClaimFromRoleCommandValidator"/> class.
    /// </summary>
    public RemoveClaimFromRoleCommandValidator()
    {
        RuleFor(x => x.RoleId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationRoleIdRequired);

        RuleFor(x => x.ClaimValue)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationClaimValueRequired)
            .Must(claim => PermissionExtensions.GetAllStringValues().Contains(claim))
            .WithLocalizedMessage(ErrorCodes.ValidationClaimDoesNotExist);
    }
}
