namespace Crm.Api.Options;

/// <summary>
/// Configuration settings controlling initial system bootstrap endpoints.
/// </summary>
public sealed class BootstrapOptions
{
    /// <summary>
    /// Configuration section name for bootstrap settings.
    /// </summary>
    public const string Position = "Bootstrap";

    /// <summary>
    /// Gets or sets a value indicating whether anonymous creation of the first administrator
    /// via <c>POST /api/v1/users</c> is enabled. Defaults to <see langword="false"/> for secure-by-default
    /// public server deployments (where <c>yavir create-admin</c> initializes the admin); enabled explicitly
    /// in Development and laptop Compose configurations.
    /// </summary>
    public bool AllowAnonymousFirstAdmin { get; set; }
}
