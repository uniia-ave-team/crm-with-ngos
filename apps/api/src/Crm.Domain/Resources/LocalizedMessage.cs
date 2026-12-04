namespace Crm.Domain.Resources;

/// <summary>
/// Represents a culture-independent localization payload pairing a resource key (for example, <c>str00001</c>)
/// with optional format arguments for deferred culture-aware rendering.
/// </summary>
/// <param name="Code">The sequential resource key in <c>Messages.resx</c>.</param>
/// <param name="Args">The optional format arguments substituted into the localized template.</param>
public sealed record LocalizedMessage(string Code, IReadOnlyList<object?> Args)
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizedMessage"/> class with no format arguments.
    /// </summary>
    /// <param name="code">The sequential resource key in <c>Messages.resx</c>.</param>
    public LocalizedMessage(string code)
        : this(code, [])
    {
    }

    /// <summary>
    /// Creates a <see cref="LocalizedMessage"/> from a resource key and optional format arguments.
    /// </summary>
    /// <param name="code">The sequential resource key in <c>Messages.resx</c>.</param>
    /// <param name="args">The optional format arguments substituted into the localized template.</param>
    /// <returns>A new <see cref="LocalizedMessage"/> instance.</returns>
    public static LocalizedMessage Create(string code, params object?[] args)
        => new(code, args);
}
