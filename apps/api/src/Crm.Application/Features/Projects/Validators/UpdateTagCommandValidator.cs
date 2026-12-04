using Crm.Application.Common.Validators;
using Crm.Application.Features.Projects.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Projects.Validators;

/// <summary>
/// Provides validation rules for <see cref="UpdateTagCommand"/>.
/// </summary>
public sealed class UpdateTagCommandValidator : AbstractValidator<UpdateTagCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateTagCommandValidator"/> class.
    /// </summary>
    public UpdateTagCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationProjectIdRequired);

        RuleFor(x => x.TagId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTagIdRequired);

        RuleFor(x => x.Title)
            .ValidTagTitle();
    }
}
