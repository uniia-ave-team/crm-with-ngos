using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="DeleteTaskAttachmentCommand"/>.
/// </summary>
public sealed class DeleteTaskAttachmentCommandValidator : AbstractValidator<DeleteTaskAttachmentCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DeleteTaskAttachmentCommandValidator"/> class.
    /// </summary>
    public DeleteTaskAttachmentCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TaskId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTaskIdRequired);

        RuleFor(x => x.AttachmentId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationAttachmentIdRequired);
    }
}
