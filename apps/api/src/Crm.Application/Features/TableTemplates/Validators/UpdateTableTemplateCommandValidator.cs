using Crm.Application.Common.Validators;
using Crm.Application.Dtos.Common;
using Crm.Application.Features.TableTemplates.Commands;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.TableTemplates.Validators;

/// <summary>
/// Provides validation rules for the <see cref="UpdateTableTemplateCommand"/>.
/// </summary>
public sealed class UpdateTableTemplateCommandValidator : AbstractValidator<UpdateTableTemplateCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateTableTemplateCommandValidator"/> class.
    /// </summary>
    public UpdateTableTemplateCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTemplateIdRequired);

        RuleFor(x => x.Name)
            .ApplyRequiredTextRules(
                CustomTableValidationConstants.MaxNameLength,
                ErrorCodes.ValidationTemplateNameRequired,
                ErrorCodes.ValidationTemplateNameMaxLength);

        RuleFor(x => x.Description)
            .ApplyOptionalTextRules(
                CustomTableValidationConstants.MaxDescriptionLength,
                ErrorCodes.ValidationDescriptionMaxLength)
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.Fields)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationAtLeastOneFieldRequired)
            .SetValidator(new FieldListValidator<FieldDefinitionDto>());
    }
}
