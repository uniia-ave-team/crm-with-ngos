using Crm.Domain.Constants.Validation;
using Crm.Domain.Exceptions;
using Crm.Domain.Interfaces.Entities;
using Crm.Domain.Resources;

namespace Crm.Domain.Extensions;

/// <summary>
/// Contains extension methods for validating collections of <see cref="IFieldDefinition"/>.
/// </summary>
public static class FieldDefinitionExtensions
{
    /// <summary>
    /// Validates that the field collection contains non-blank, length-bounded, case-insensitively unique field names
    /// and unique display orders starting from 0, optionally allowing an empty schema collection.
    /// </summary>
    /// <typeparam name="T">The type implementing <see cref="IFieldDefinition"/>.</typeparam>
    /// <param name="entities">The collection of ordered field definitions to validate.</param>
    /// <param name="allowEmpty">When <see langword="true"/>, an empty collection is considered valid.</param>
    /// <exception cref="DomainValidationException">
    /// Thrown when <paramref name="allowEmpty"/> is <see langword="false"/> and the collection is null or empty,
    /// or when any field name is blank, exceeds <see cref="FieldSchemaValidationConstants.MaxNameLength"/>, or duplicates another field name.
    /// </exception>
    /// <exception cref="DuplicateFieldOrderException">Thrown when duplicate display order values are found.</exception>
    /// <exception cref="NonSequentialFieldOrderException">Thrown when order numbers are not sequential starting from zero.</exception>
    public static void EnsureValidFieldSchema<T>(this IEnumerable<T>? entities, bool allowEmpty = false)
        where T : IFieldDefinition
    {
        var list = entities as IReadOnlyCollection<T> ?? (entities is null ? [] : [.. entities]);

        if (list.Count == 0)
        {
            if (allowEmpty)
            {
                return;
            }

            throw new DomainValidationException(ErrorCodes.FieldSchemaEmpty);
        }

        var seenNames = new HashSet<string>(list.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var field in list)
        {
            string trimmedName = field.Name?.Trim() ?? string.Empty;
            if (trimmedName.Length == 0)
            {
                throw new DomainValidationException(ErrorCodes.ValidationFieldNameRequired);
            }

            if (trimmedName.Length > FieldSchemaValidationConstants.MaxNameLength)
            {
                throw new DomainValidationException(
                    ErrorCodes.ValidationFieldNameMaxLength,
                    FieldSchemaValidationConstants.MaxNameLength);
            }

            if (!seenNames.Add(trimmedName))
            {
                throw new DomainValidationException(ErrorCodes.ValidationFieldNamesUnique);
            }
        }

        list.EnsureSequentialOrders(
            onNonSequential: static () => new NonSequentialFieldOrderException(),
            onDuplicate: static () => new DuplicateFieldOrderException());
    }
}
