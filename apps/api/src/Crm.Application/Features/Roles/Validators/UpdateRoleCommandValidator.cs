using Crm.Application.Common.Validators;
using Crm.Application.Features.Roles.Commands;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Roles.Validators;

/// <summary>
/// Provides validation rules for the <see cref="UpdateRoleCommand"/>.
/// </summary>
public sealed class UpdateRoleCommandValidator : AbstractValidator<UpdateRoleCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateRoleCommandValidator"/> class.
    /// </summary>
    public UpdateRoleCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationRoleIdRequired);

        RuleFor(x => x.NewName)
            .ApplyRequiredTextRules(
                AuthRoleValidationConstants.MaxNameLength,
                ErrorCodes.ValidationRoleNameRequired,
                ErrorCodes.ValidationRoleNameMaxLength);

        RuleFor(x => x.FeminitiveName)
            .ApplyOptionalNonBlankTextRules(
                AuthRoleValidationConstants.MaxFeminitiveNameLength,
                ErrorCodes.ValidationFeminitiveNameNotBlank,
                ErrorCodes.ValidationFeminitiveNameMaxLength)
            .When(x => x.FeminitiveName is not null);

        RuleFor(x => x.PluralName)
            .ApplyOptionalNonBlankTextRules(
                AuthRoleValidationConstants.MaxPluralNameLength,
                ErrorCodes.ValidationPluralNameNotBlank,
                ErrorCodes.ValidationPluralNameMaxLength)
            .When(x => x.PluralName is not null);
    }
}
