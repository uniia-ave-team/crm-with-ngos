using Crm.Application.Common.Validators;
using Crm.Application.Features.Projects.Commands;
using Crm.Domain.Extensions;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Projects.Validators;

/// <summary>
/// Provides validation rules for <see cref="CreateProjectCommand"/>.
/// </summary>
public sealed class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateProjectCommandValidator"/> class.
    /// </summary>
    public CreateProjectCommandValidator()
    {
        RuleFor(x => x.Title)
            .ValidProjectTitle();

        RuleFor(x => x.Description)
            .ValidProjectDescription();

        RuleFor(x => x.Visibility)
            .IsInEnum().WithLocalizedMessage(ErrorCodes.ValidationInvalidProjectVisibility);

        RuleFor(x => x.StartDate)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationStartDateRequired);

        RuleFor(x => x.EndDate)
            .Must((command, endDate) => endDate!.Value.ToUtc() >= command.StartDate.ToUtc())
            .WithLocalizedMessage(ErrorCodes.InvalidDateRange)
            .When(x => x.EndDate.HasValue);
    }
}
