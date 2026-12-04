using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="UnassignUserFromTaskCommand"/>.
/// </summary>
public sealed class UnassignUserFromTaskCommandValidator : AbstractValidator<UnassignUserFromTaskCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UnassignUserFromTaskCommandValidator"/> class.
    /// </summary>
    public UnassignUserFromTaskCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TaskId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTaskIdRequired);

        RuleFor(x => x.UserId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationUserIdRequired);
    }
}
