using Crm.Application.Common.Validators;
using Crm.Application.Features.CustomRecords.Validators;
using Crm.Application.Features.Users.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for <see cref="UpdateUserCustomFieldsCommand"/>, reusing
/// shared custom-record JSONB payload validation rules.
/// </summary>
public sealed class UpdateUserCustomFieldsCommandValidator : AbstractValidator<UpdateUserCustomFieldsCommand>
{
    /// <summary>
    /// Maximum allowed character length for individual string values stored inside <see cref="Domain.Entities.User.CustomFields"/>.
    /// </summary>
    public const int MaxStringValueLength = 500;

    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateUserCustomFieldsCommandValidator"/> class.
    /// </summary>
    public UpdateUserCustomFieldsCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationUserIdRequired);

        RuleFor(x => x.Data)
            .ApplyCustomRecordDataRules(MaxStringValueLength);
    }
}
