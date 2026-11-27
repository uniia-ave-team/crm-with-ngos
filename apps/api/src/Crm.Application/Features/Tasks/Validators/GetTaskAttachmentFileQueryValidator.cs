using Crm.Application.Common.Validators;
using Crm.Application.Features.Tasks.Queries;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides validation rules for <see cref="GetTaskAttachmentFileQuery"/>.
/// </summary>
public sealed class GetTaskAttachmentFileQueryValidator : AbstractValidator<GetTaskAttachmentFileQuery>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GetTaskAttachmentFileQueryValidator"/> class.
    /// </summary>
    public GetTaskAttachmentFileQueryValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TaskId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTaskIdRequired);

        RuleFor(x => x.AttachmentId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationAttachmentIdRequired);
    }
}
