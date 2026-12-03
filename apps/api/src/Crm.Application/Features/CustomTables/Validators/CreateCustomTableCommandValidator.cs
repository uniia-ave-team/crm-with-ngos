using Crm.Application.Common.Validators;
using Crm.Application.Dtos.Common;
using Crm.Application.Features.CustomTables.Commands;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.CustomTables.Validators;

/// <summary>
/// Provides validation rules for the <see cref="CreateCustomTableCommand"/>.
/// </summary>
public sealed class CreateCustomTableCommandValidator : AbstractValidator<CreateCustomTableCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateCustomTableCommandValidator"/> class.
    /// </summary>
    public CreateCustomTableCommandValidator()
    {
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

        RuleFor(x => x.Fields)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationAtLeastOneFieldRequired)
            .SetValidator(new FieldListValidator<FieldDefinitionDto>());
    }
}
