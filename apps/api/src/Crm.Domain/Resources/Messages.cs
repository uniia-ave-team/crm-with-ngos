using System.Resources;

namespace Crm.Domain.Resources;

/// <summary>
/// Provides access to the <see cref="ResourceManager"/> backing <c>Messages.resx</c>
/// and any compiled satellite resource assemblies (<c>Messages.&lt;culture&gt;.resx</c>).
/// </summary>
public static class Messages
{
    /// <summary>
    /// Gets the <see cref="ResourceManager"/> instance for <c>Messages.resx</c>.
    /// </summary>
    public static ResourceManager ResourceManager { get; } =
        new("Crm.Domain.Resources.Messages", typeof(Messages).Assembly);
}
