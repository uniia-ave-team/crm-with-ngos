using System.Collections.Frozen;
using Crm.Domain.Enums;

namespace Crm.Domain.Extensions;

/// <summary>
/// Provides zero-allocation extension methods for converting <see cref="AccessRight"/> values
/// into canonical claim strings.
/// </summary>
public static class PermissionExtensions
{
    private const string PermissionPrefix = "Permissions";

    private static readonly string?[] ClaimsByOrdinal = BuildClaimsLookup();

    private static readonly FrozenSet<string> AllPermissions = ClaimsByOrdinal
        .Where(static claim => claim is not null)
        .Cast<string>()
        .ToFrozenSet(StringComparer.Ordinal);

    /// <summary>
    /// Converts a permission enum to its canonical string claim representation (e.g., <c>"Permissions.CreateProject"</c>)
    /// without allocating a new string for defined <see cref="AccessRight"/> values.
    /// </summary>
    /// <param name="permission">The access right permission to convert.</param>
    /// <returns>The prefixed permission claim value.</returns>
    public static string ToClaimValue(this AccessRight permission)
    {
        int index = (byte)permission;
        return (uint)index < (uint)ClaimsByOrdinal.Length && ClaimsByOrdinal[index] is { } cached
            ? cached
            : $"{PermissionPrefix}.{permission}";
    }

    /// <summary>
    /// Returns all permissions as string values for Identity / Claims assignment.
    /// </summary>
    /// <returns>An immutable set containing all canonical permission claim values.</returns>
    public static IReadOnlySet<string> GetAllStringValues() => AllPermissions;

    private static string?[] BuildClaimsLookup()
    {
        AccessRight[] values = Enum.GetValues<AccessRight>();
        int maxOrdinal = 0;

        foreach (AccessRight value in values)
        {
            int ordinal = (byte)value;
            if (ordinal > maxOrdinal)
            {
                maxOrdinal = ordinal;
            }
        }

        var claims = new string?[maxOrdinal + 1];

        foreach (AccessRight value in values)
        {
            claims[(byte)value] = $"{PermissionPrefix}.{value}";
        }

        return claims;
    }
}
