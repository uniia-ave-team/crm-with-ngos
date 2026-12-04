using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Commands;
using Crm.Domain.Extensions;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="UpdateTaskCommand"/>.
/// </summary>
public sealed class UpdateTaskCommandValidator : AbstractValidator<UpdateTaskCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateTaskCommandValidator"/> class.
    /// </summary>
    public UpdateTaskCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TaskId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTaskIdRequired);

        RuleFor(x => x.TopicId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTopicIdRequired);

        RuleFor(x => x.Title)
            .ValidTaskTitle();

        RuleFor(x => x.Description)
            .ValidTaskDescription(x => x.Description);

        RuleFor(x => x.Status)
            .IsInEnum().WithLocalizedMessage(ErrorCodes.ValidationInvalidTaskStatus);

        RuleFor(x => x.Priority)
            .IsInEnum().WithLocalizedMessage(ErrorCodes.ValidationInvalidTaskPriority);

        RuleFor(x => x.StartDate)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationStartDateRequired);

        RuleFor(x => x.EndDate)
            .Must((command, endDate) => endDate!.Value.ToUtc() >= command.StartDate.ToUtc())
            .WithLocalizedMessage(ErrorCodes.InvalidDateRange)
            .When(x => x.EndDate.HasValue);

        RuleFor(x => x.ExternalLinks)
            .ValidTaskExternalLinks();

        RuleFor(x => x.Metadata)
            .ValidTaskMetadata();

        RuleForEach(x => x.AssigneeIds)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationUserIdRequired)
            .When(x => !x.AssignAll && x.AssigneeIds is not null);

        RuleForEach(x => x.TagIds)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTagIdRequired)
            .When(x => x.TagIds is not null);
    }
}
