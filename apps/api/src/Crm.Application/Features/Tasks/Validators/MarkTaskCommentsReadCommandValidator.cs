using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="MarkTaskCommentsReadCommand"/>.
/// </summary>
public sealed class MarkTaskCommentsReadCommandValidator : AbstractValidator<MarkTaskCommentsReadCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MarkTaskCommentsReadCommandValidator"/> class.
    /// </summary>
    public MarkTaskCommentsReadCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TaskId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTaskIdRequired);
    }
}
