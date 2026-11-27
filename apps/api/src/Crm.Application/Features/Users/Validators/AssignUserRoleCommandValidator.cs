using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for the <see cref="AssignUserRoleCommand"/>.
/// </summary>
public sealed class AssignUserRoleCommandValidator : AbstractValidator<AssignUserRoleCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AssignUserRoleCommandValidator"/> class.
    /// </summary>
    public AssignUserRoleCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationUserIdRequired);

        RuleFor(x => x.RoleId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationRoleIdRequired);
    }
}
