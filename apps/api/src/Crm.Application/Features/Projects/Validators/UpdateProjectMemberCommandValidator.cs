using Crm.Application.Common.Validators;
using Crm.Application.Features.Projects.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Projects.Validators;

/// <summary>
/// Provides validation rules for <see cref="UpdateProjectMemberCommand"/>.
/// </summary>
public sealed class UpdateProjectMemberCommandValidator : AbstractValidator<UpdateProjectMemberCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateProjectMemberCommandValidator"/> class.
    /// </summary>
    public UpdateProjectMemberCommandValidator()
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
