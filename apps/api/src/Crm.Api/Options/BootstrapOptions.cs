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
    /// via <c>POST /api/v1/users</c> is enabled. Defaults to <see langword="true"/> for local setups;
    /// set to <see langword="false"/> on public servers where <c>crm create-admin</c> initializes the admin.
    /// </summary>
    public bool AllowAnonymousFirstAdmin { get; set; } = true;
}
