using Crm.Application.Common.Validators;
using Crm.Application.Features.CustomRecords.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.CustomRecords.Validators;

/// <summary>
/// Provides validation rules for the <see cref="CreateCustomRecordCommand"/>.
/// </summary>
public sealed class CreateCustomRecordCommandValidator : AbstractValidator<CreateCustomRecordCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CreateCustomRecordCommandValidator"/> class.
    /// </summary>
    public CreateCustomRecordCommandValidator()
    {
        RuleFor(x => x.CustomTableId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationTableIdRequired);

        RuleFor(x => x.Data)
            .ApplyCustomRecordDataRules();

        this.ApplyRecordPlacementRules(
            x => x.PreviousRecordId,
            x => x.NextRecordId);
    }
}
