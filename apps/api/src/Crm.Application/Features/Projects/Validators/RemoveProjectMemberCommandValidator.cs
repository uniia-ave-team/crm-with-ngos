using Crm.Application.Common.Validators;
using Crm.Application.Features.Projects.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Projects.Validators;

/// <summary>
/// Provides validation rules for <see cref="RemoveProjectMemberCommand"/>.
/// </summary>
public sealed class RemoveProjectMemberCommandValidator : AbstractValidator<RemoveProjectMemberCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RemoveProjectMemberCommandValidator"/> class.
    /// </summary>
    public RemoveProjectMemberCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.UserId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationUserIdRequired);
    }
}
