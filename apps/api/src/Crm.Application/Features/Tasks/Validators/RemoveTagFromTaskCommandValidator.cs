using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="RemoveTagFromTaskCommand"/>.
/// </summary>
public sealed class RemoveTagFromTaskCommandValidator : AbstractValidator<RemoveTagFromTaskCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RemoveTagFromTaskCommandValidator"/> class.
    /// </summary>
    public RemoveTagFromTaskCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TaskId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTaskIdRequired);

        RuleFor(x => x.TagId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTagIdRequired);
    }
}
