using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="UpdateTaskCommentCommand"/>.
/// </summary>
public sealed class UpdateTaskCommentCommandValidator : AbstractValidator<UpdateTaskCommentCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateTaskCommentCommandValidator"/> class.
    /// </summary>
    public UpdateTaskCommentCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TaskId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTaskIdRequired);

        RuleFor(x => x.CommentId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationCommentIdRequired);

        RuleFor(x => x.Content)
            .ValidTaskCommentContent();
    }
}
