using Crm.Application.Common.Validators;
using Crm.Application.Features.Projects.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Projects.Validators;

/// <summary>
/// Provides validation rules for <see cref="CreateTopicCommand"/>.
/// </summary>
public sealed class CreateTopicCommandValidator : AbstractValidator<CreateTopicCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateTopicCommandValidator"/> class.
    /// </summary>
    public CreateTopicCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.Title)
            .ValidTopicTitle();
    }
}
