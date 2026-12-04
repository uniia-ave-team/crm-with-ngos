using Crm.Application.Common.Validators;
using Crm.Application.Features.Roles.Commands;
using Crm.Domain.Extensions;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Roles.Validators;

/// <summary>
/// Provides validation rules for the <see cref="AddClaimToRoleCommand"/>.
/// </summary>
public sealed class AddClaimToRoleCommandValidator : AbstractValidator<AddClaimToRoleCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddClaimToRoleCommandValidator"/> class.
    /// </summary>
    public AddClaimToRoleCommandValidator()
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
