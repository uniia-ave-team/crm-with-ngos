using Crm.Domain.Resources;

namespace Crm.Domain.Exceptions;

/// <summary>
/// Represents an exception that is thrown when a specific field or property of an entity is missing, null, or empty.
/// </summary>
/// <typeparam name="T">The type of the entity.</typeparam>
/// <param name="fieldName">The missing field or property name.</param>
public sealed class EntityFieldNotFoundException<T>(string fieldName)
    : NotFoundException(ErrorCodes.EntityFieldNotFound, fieldName, typeof(T).Name);
