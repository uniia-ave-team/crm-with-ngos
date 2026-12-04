using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Commands;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for the <see cref="UpdateUserProfileCommand"/>.
/// </summary>
public sealed class UpdateUserProfileCommandValidator : AbstractValidator<UpdateUserProfileCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateUserProfileCommandValidator"/> class.
    /// </summary>
    public UpdateUserProfileCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationUserIdRequired);

        RuleFor(x => x.FirstName)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationFirstNameRequired)
            .MaximumLength(UserValidationConstants.MaxFirstNameLength)
            .WithLocalizedMessage(ErrorCodes.ValidationFirstNameMaxLength, UserValidationConstants.MaxFirstNameLength);

        RuleFor(x => x.LastName)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationLastNameRequired)
            .MaximumLength(UserValidationConstants.MaxLastNameLength)
            .WithLocalizedMessage(ErrorCodes.ValidationLastNameMaxLength, UserValidationConstants.MaxLastNameLength);

        RuleFor(x => x.Patronymic)
            .MaximumLength(UserValidationConstants.MaxPatronymicLength)
            .WithLocalizedMessage(ErrorCodes.ValidationPatronymicMaxLength, UserValidationConstants.MaxPatronymicLength)
            .When(x => !string.IsNullOrEmpty(x.Patronymic));

        RuleFor(x => x.PhoneNumber)
            .MaximumLength(UserValidationConstants.MaxPhoneNumberLength)
            .WithLocalizedMessage(ErrorCodes.ValidationPhoneNumberMaxLength, UserValidationConstants.MaxPhoneNumberLength)
            .When(x => !string.IsNullOrEmpty(x.PhoneNumber));

        RuleFor(x => x.Country)
            .MaximumLength(UserValidationConstants.MaxCountryLength)
            .WithLocalizedMessage(ErrorCodes.ValidationCountryMaxLength, UserValidationConstants.MaxCountryLength)
            .When(x => !string.IsNullOrEmpty(x.Country));

        RuleFor(x => x.EmergencyContact)
            .MaximumLength(UserValidationConstants.MaxEmergencyContactLength)
            .WithLocalizedMessage(ErrorCodes.ValidationEmergencyContactMaxLength, UserValidationConstants.MaxEmergencyContactLength)
            .When(x => !string.IsNullOrEmpty(x.EmergencyContact));

        RuleFor(x => x.PreferredLanguage)
            .MaximumLength(UserValidationConstants.MaxPreferredLanguageLength)
            .WithLocalizedMessage(ErrorCodes.ValidationPreferredLanguageMaxLength, UserValidationConstants.MaxPreferredLanguageLength)
            .When(x => !string.IsNullOrEmpty(x.PreferredLanguage));

        RuleFor(x => x.Pronouns)
            .MaximumLength(UserValidationConstants.MaxPronounsLength)
            .WithLocalizedMessage(ErrorCodes.ValidationPronounsMaxLength, UserValidationConstants.MaxPronounsLength)
            .When(x => !string.IsNullOrEmpty(x.Pronouns));

        RuleFor(x => x.PronounCategory)
            .IsInEnum().WithLocalizedMessage(ErrorCodes.ValidationInvalidPronounCategory)
            .When(x => x.PronounCategory.HasValue);
    }
}
