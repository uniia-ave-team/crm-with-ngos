using Crm.Application.Common.Consts;
using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Queries;
using Crm.Domain.Extensions;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="GetProjectTasksQuery"/>.
/// </summary>
public sealed class GetProjectTasksQueryValidator : AbstractValidator<GetProjectTasksQuery>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GetProjectTasksQueryValidator"/> class.
    /// </summary>
    public GetProjectTasksQueryValidator()
    {
        RuleFor(x => x.ProjectId)
            .Must(id => id != Guid.Empty).WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired)
            .When(x => x.ProjectId.HasValue);

        RuleFor(x => x.TopicId)
            .Must(id => id != Guid.Empty).WithLocalizedMessage(ErrorCodes.ValidationTopicIdRequired)
            .When(x => x.TopicId.HasValue);

        RuleFor(x => x.Filter)
            .Must(f => string.Equals(f!.Trim(), TaskFilterConstants.MineFilterValue, StringComparison.OrdinalIgnoreCase))
            .WithLocalizedMessage(ErrorCodes.ValidationTaskFilterInvalid, TaskFilterConstants.MineFilterValue)
            .When(x => !string.IsNullOrWhiteSpace(x.Filter));

        RuleFor(x => x.Status)
            .IsInEnum().WithLocalizedMessage(ErrorCodes.ValidationInvalidTaskStatus)
            .When(x => x.Status.HasValue);

        RuleFor(x => x.Priority)
            .IsInEnum().WithLocalizedMessage(ErrorCodes.ValidationInvalidTaskPriority)
            .When(x => x.Priority.HasValue);

        RuleForEach(x => x.TagIds)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTagIdRequired)
            .When(x => x.TagIds is not null);

        RuleFor(x => x.StartDateTo)
            .Must((query, startDateTo) => startDateTo!.Value.ToUtc() >= query.StartDateFrom!.Value.ToUtc())
            .WithLocalizedMessage(ErrorCodes.InvalidDateRange)
            .When(x => x.StartDateFrom.HasValue && x.StartDateTo.HasValue);

        RuleFor(x => x.EndDateTo)
            .Must((query, endDateTo) => endDateTo!.Value.ToUtc() >= query.EndDateFrom!.Value.ToUtc())
            .WithLocalizedMessage(ErrorCodes.InvalidDateRange)
            .When(x => x.EndDateFrom.HasValue && x.EndDateTo.HasValue);

        Include(new PagedSearchQueryValidationRules());
    }
}
