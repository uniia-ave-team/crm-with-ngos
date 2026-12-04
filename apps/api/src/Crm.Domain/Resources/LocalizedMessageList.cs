namespace Crm.Domain.Resources;

/// <summary>
/// Represents a composite list of <see cref="LocalizedMessage"/> items joined by a separator
/// when formatted for a specific culture (for example, multiple ASP.NET Core Identity errors).
/// </summary>
/// <param name="Items">The localized message entries to format and join.</param>
/// <param name="Separator">The delimiter inserted between formatted messages.</param>
public sealed record LocalizedMessageList(
    IReadOnlyList<LocalizedMessage> Items,
    string Separator = " | ");
