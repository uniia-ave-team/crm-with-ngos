using Crm.Domain.Enums;
using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Represents an exception that is thrown when an entity already exists in the data store.
/// </summary>
/// <param name="entityType">The logical type name of the conflicting entity.</param>
/// <param name="key">The optional conflicting key value.</param>
public sealed class EntityAlreadyExistsException(string entityType, object? key = null)
    : ConflictException(
        key is null
            ? LocalizedMessage.Create(ErrorCodes.EntityAlreadyExists, entityType)
            : LocalizedMessage.Create(ErrorCodes.EntityAlreadyExistsByKey, entityType, key),
        ConflictKind.UniqueViolation);
