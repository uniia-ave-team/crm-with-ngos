using System.ComponentModel.DataAnnotations;

namespace Crm.Infrastructure.Options;

/// <summary>
/// Configuration options for JWT token signing, validation, and token lifetime policies.
/// </summary>
public sealed class JwtOptions
{
    /// <summary>
    /// The configuration section name used to bind these options from the settings file.
    /// </summary>
    public const string Position = "JwtOptions";

    /// <summary>
    /// Gets or sets the symmetric signing secret used to sign and validate JWT tokens.
    /// </summary>
    [Required(ErrorMessage = "JWT Secret is required")]
    [MinLength(32, ErrorMessage = "JWT Secret must be at least 32 characters long")]
    public string Secret { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the dedicated secret used for encrypting persisted <see cref="Domain.Entities.UserActionToken"/> metadata.
    /// Keeping this separate from <see cref="Secret"/> allows independent rotation of the JWT signing secret.
    /// </summary>
    [Required(ErrorMessage = "ActionTokenSecret is required")]
    [MinLength(32, ErrorMessage = "ActionTokenSecret must be at least 32 characters long")]
    public string ActionTokenSecret { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the expected JWT issuer (<c>iss</c>).
    /// </summary>
    [Required]
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the expected JWT audience (<c>aud</c>).
    /// </summary>
    [Required]
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets expiry time for Access Token in minutes (e.g., 15-60 minutes).
    /// </summary>
    [Range(1, 60, ErrorMessage = "AccessTokenExpiryMinutes must be between 1 and 60.")]
    public int AccessTokenExpiryMinutes { get; set; } = 15;

    /// <summary>
    /// Gets or sets expiry time for Refresh Token in days (e.g., 7 days).
    /// </summary>
    [Range(1, 365, ErrorMessage = "RefreshTokenExpiryDays must be between 1 and 365.")]
    public int RefreshTokenExpiryDays { get; set; } = 7;

    /// <summary>
    /// Gets or sets expiry time for Invitation Token in hours (e.g., 48 hours).
    /// </summary>
    [Range(1, 8760, ErrorMessage = "InvitationTokenExpiryHours must be between 1 and 8760.")]
    public int InvitationTokenExpiryHours { get; set; } = 48;

    /// <summary>
    /// Gets or sets expiry time for Reset Password Token in hours (e.g., 72 hours).
    /// </summary>
    [Range(1, 8760, ErrorMessage = "ResetPasswordTokenExpiryHours must be between 1 and 8760.")]
    public int ResetPasswordTokenExpiryHours { get; set; } = 72;
}
