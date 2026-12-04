using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="AddTagToTaskCommand"/>.
/// </summary>
public sealed class AddTagToTaskCommandValidator : AbstractValidator<AddTagToTaskCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AddTagToTaskCommandValidator"/> class.
    /// </summary>
    public AddTagToTaskCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TaskId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTaskIdRequired);

        RuleFor(x => x.TagId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTagIdRequired);
    }
}
