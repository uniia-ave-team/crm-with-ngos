using Crm.Application.Common.Validators;
using Crm.Application.Features.CustomRecords.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.CustomRecords.Validators;

/// <summary>
/// Provides validation rules for <see cref="MoveCustomRecordCommand"/>.
/// </summary>
public sealed class MoveCustomRecordCommandValidator : AbstractValidator<MoveCustomRecordCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MoveCustomRecordCommandValidator"/> class.
    /// </summary>
    public MoveCustomRecordCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationCustomRecordIdRequired);

        this.ApplyRecordPlacementRules(
            x => x.PreviousRecordId,
            x => x.NextRecordId,
            selfIdAccessor: cmd => cmd.Id);
    }
}
