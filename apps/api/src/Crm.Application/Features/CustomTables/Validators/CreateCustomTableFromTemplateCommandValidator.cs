using Crm.Application.Common.Validators;
using Crm.Application.Features.CustomTables.Commands;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.CustomTables.Validators;

/// <summary>
/// Provides validation rules for the <see cref="CreateCustomTableFromTemplateCommand"/>.
/// </summary>
public sealed class CreateCustomTableFromTemplateCommandValidator : AbstractValidator<CreateCustomTableFromTemplateCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateCustomTableFromTemplateCommandValidator"/> class.
    /// </summary>
    public CreateCustomTableFromTemplateCommandValidator()
    {
        RuleFor(x => x.SourceTemplateId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationSourceTemplateIdRequired);

        RuleFor(x => x.Name)
            .ApplyRequiredTextRules(
                CustomTableValidationConstants.MaxNameLength,
                ErrorCodes.ValidationTableNameRequired,
                ErrorCodes.ValidationTableNameMaxLength);

        RuleFor(x => x.Description)
            .ApplyOptionalTextRules(
                CustomTableValidationConstants.MaxDescriptionLength,
                ErrorCodes.ValidationDescriptionMaxLength)
            .When(x => !string.IsNullOrEmpty(x.Description));
    }
}
