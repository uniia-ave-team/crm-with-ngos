using Crm.Application.Common.Validators;
using Crm.Application.Dtos.CustomTables;
using Crm.Application.Features.CustomTables.Commands;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.CustomTables.Validators;

/// <summary>
/// Provides validation rules for the <see cref="UpdateCustomTableCommand"/>.
/// </summary>
public sealed class UpdateCustomTableCommandValidator : AbstractValidator<UpdateCustomTableCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateCustomTableCommandValidator"/> class.
    /// </summary>
    public UpdateCustomTableCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTableIdRequired);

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
            .SetValidator(new IdentifiableFieldListValidator<UpdateCustomFieldDto>());
    }
}
