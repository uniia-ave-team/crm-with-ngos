using Crm.Application.Common.Validators;
using Crm.Application.Features.Projects.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Projects.Validators;

/// <summary>
/// Provides validation rules for <see cref="UpdateTopicCommand"/>.
/// </summary>
public sealed class UpdateTopicCommandValidator : AbstractValidator<UpdateTopicCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateTopicCommandValidator"/> class.
    /// </summary>
    public UpdateTopicCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TopicId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTopicIdRequired);

        RuleFor(x => x.Title)
            .ValidTopicTitle();
    }
}
