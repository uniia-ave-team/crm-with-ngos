using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="UpdateTaskStatusCommand"/>.
/// </summary>
public sealed class UpdateTaskStatusCommandValidator : AbstractValidator<UpdateTaskStatusCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateTaskStatusCommandValidator"/> class.
    /// </summary>
    public UpdateTaskStatusCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TaskId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTaskIdRequired);

        RuleFor(x => x.Status)
            .IsInEnum().WithLocalizedMessage(ErrorCodes.ValidationInvalidTaskStatus);

        RuleFor(x => x.TopicId)
            .Must(id => id != Guid.Empty).WithLocalizedMessage(ErrorCodes.ValidationTopicIdRequired)
            .When(x => x.TopicId.HasValue);
    }
}
