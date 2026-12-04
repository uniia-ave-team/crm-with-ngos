using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Queries;
using Crm.Domain.Constants;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="GetTaskCommentsQuery"/>.
/// </summary>
public sealed class GetTaskCommentsQueryValidator : AbstractValidator<GetTaskCommentsQuery>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GetTaskCommentsQueryValidator"/> class.
    /// </summary>
    public GetTaskCommentsQueryValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TaskId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTaskIdRequired);

        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(PaginationConstants.MinPageNumber)
            .WithLocalizedMessage(ErrorCodes.ValidationPageNumberMin, PaginationConstants.MinPageNumber);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(PaginationConstants.MinPageSize, PaginationConstants.MaxPageSize)
            .WithLocalizedMessage(ErrorCodes.ValidationPageSizeRange, PaginationConstants.MinPageSize, PaginationConstants.MaxPageSize);
    }
}
