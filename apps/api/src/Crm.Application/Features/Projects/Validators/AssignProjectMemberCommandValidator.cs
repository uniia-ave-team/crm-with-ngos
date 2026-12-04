using Crm.Application.Common.Validators;
using Crm.Application.Features.Projects.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Projects.Validators;

/// <summary>
/// Provides validation rules for <see cref="AssignProjectMemberCommand"/>.
/// </summary>
public sealed class AssignProjectMemberCommandValidator : AbstractValidator<AssignProjectMemberCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AssignProjectMemberCommandValidator"/> class.
    /// </summary>
    public AssignProjectMemberCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.UserId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationUserIdRequired);

        RuleFor(x => x.RoleTitle)
            .ValidProjectRoleTitle();

        RuleFor(x => x.Claim)
            .IsInEnum().WithLocalizedMessage(ErrorCodes.ValidationInvalidProjectClaim);
    }
}
