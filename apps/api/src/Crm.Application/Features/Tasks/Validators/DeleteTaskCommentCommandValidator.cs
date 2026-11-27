using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="DeleteTaskCommentCommand"/>.
/// </summary>
public sealed class DeleteTaskCommentCommandValidator : AbstractValidator<DeleteTaskCommentCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteTaskCommentCommandValidator"/> class.
    /// </summary>
    public DeleteTaskCommentCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TaskId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTaskIdRequired);

        RuleFor(x => x.CommentId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationCommentIdRequired);
    }
}
