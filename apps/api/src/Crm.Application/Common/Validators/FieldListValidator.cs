using Crm.Domain.Constants.Validation;
using Crm.Domain.Interfaces.Entities;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Common.Validators;

/// <summary>
/// Provides validation rules for collections of fields implementing <see cref="IFieldDefinition"/>.
/// </summary>
/// <typeparam name="TField">The type of the field definition, implementing <see cref="IFieldDefinition"/>.</typeparam>
public class FieldListValidator<TField> : AbstractValidator<IReadOnlyCollection<TField>>
    where TField : IFieldDefinition
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FieldListValidator{TField}"/> class
    /// and defines validation rules for field count limits and unique sequential display ordering.
    /// </summary>
    public FieldListValidator()
    {
        RuleFor(fields => fields)
            .NotNull()
            .WithLocalizedMessage(ErrorCodes.ValidationFieldCollectionNull);

        RuleForEach(fields => fields)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithLocalizedMessage(ErrorCodes.ValidationFieldItemNull)
            .SetValidator(new FieldValidationRules<TField>())
            .When(fields => fields is not null);

        RuleFor(fields => fields)
            .Must(HaveValidFieldCount)
            .WithLocalizedMessage(ErrorCodes.ValidationSchemaMaxFields, CustomRecordValidationConstants.MaxFields)
            .Must(HaveUniqueNames)
            .WithLocalizedMessage(ErrorCodes.ValidationFieldNamesUnique)
            .Must(HaveUniqueOrders)
            .WithLocalizedMessage(ErrorCodes.ValidationFieldOrdersUnique)
            .Must(HaveSequentialOrders)
            .WithLocalizedMessage(ErrorCodes.ValidationFieldOrdersSequential)
            .When(fields => fields is not null);
    }

    private static bool HaveValidFieldCount(IReadOnlyCollection<TField> fields)
        => fields.Count <= CustomRecordValidationConstants.MaxFields;

    private static bool HaveUniqueNames(IReadOnlyCollection<TField> fields)
    {
        var set = new HashSet<string>(fields.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var field in fields)
        {
            if (field is null || string.IsNullOrWhiteSpace(field.Name))
            {
                continue;
            }

            if (!set.Add(field.Name.Trim()))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HaveUniqueOrders(IReadOnlyCollection<TField> fields)
    {
        var set = new HashSet<byte>(fields.Count);
        return fields.All(f => f is not null && set.Add(f.Order));
    }

    private static bool HaveSequentialOrders(IReadOnlyCollection<TField> fields)
        => fields.All(f => f is not null && f.Order < fields.Count);
}
