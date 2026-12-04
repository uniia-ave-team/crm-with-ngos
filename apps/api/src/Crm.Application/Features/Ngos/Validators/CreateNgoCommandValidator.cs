using Crm.Application.Common.Validators;
using Crm.Application.Features.Ngos.Commands;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Ngos.Validators;

/// <summary>
/// Provides validation rules for the <see cref="CreateNgoCommand"/>.
/// </summary>
public sealed class CreateNgoCommandValidator : AbstractValidator<CreateNgoCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateNgoCommandValidator"/> class.
    /// </summary>
    public CreateNgoCommandValidator()
    {
        RuleFor(x => x.Name)
            .ApplyRequiredTextRules(
                NgoValidationConstants.MaxNameLength,
                ErrorCodes.ValidationNgoNameRequired,
                ErrorCodes.ValidationNgoNameMaxLength);
    }
}
