using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Represents an exception that is thrown when one or more entities are not found in the data store.
/// </summary>
public sealed class EntitiesNotFoundException(
    string entityType,
    IReadOnlyCollection<object> missingKeys)
    : NotFoundException(BuildLocalizedMessage(entityType, missingKeys))
{
    private static LocalizedMessage BuildLocalizedMessage(string entityType, IReadOnlyCollection<object> missingKeys)
    {
        if (missingKeys.Count == 0)
        {
            return LocalizedMessage.Create(ErrorCodes.EntitiesNotFound, entityType);
        }

        string keysString = string.Join(", ", missingKeys.Select(k => $"'{k}'"));
        return LocalizedMessage.Create(ErrorCodes.EntitiesNotFoundByKeys, entityType, keysString);
    }
}
