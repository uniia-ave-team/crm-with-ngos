namespace Crm.Application.Enums;

/// <summary>
/// Identifies the resource type to which target users are being assigned,
/// determining which global permissions and domain exception type apply.
/// </summary>
public enum AssigneeTargetKind : byte
{
    /// <summary>
    /// Assigning a user as a project member (requires <see cref="Domain.Enums.AccessRight.ViewProject"/>).
    /// </summary>
    Project = 0,

    /// <summary>
    /// Assigning user(s) to a project task (requires <see cref="Domain.Enums.AccessRight.ViewProject"/> and <see cref="Domain.Enums.AccessRight.ViewTask"/>).
    /// </summary>
    Task = 1,
}
