using Crm.Domain.Constants;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Common.Validators;

/// <summary>
/// Provides reusable FluentValidation rule builder extensions shared across feature validators
/// (null-character checks, required/optional text length rules, image file name rules, and non-empty stream checks).
/// </summary>
internal static class CommonValidationExtensions
{
    private static readonly string AllowedImageExtensionsArg =
        string.Join(", ", FileStorageConstants.AllowedExtensions);

    /// <summary>
    /// Checks whether <paramref name="value"/> is <see langword="null"/> or free of NUL (<c>'\0'</c>) characters.
    /// </summary>
    /// <param name="value">The candidate string value.</param>
    /// <returns><see langword="true"/> if safe; otherwise, <see langword="false"/>.</returns>
    public static bool ContainsNoNullChar(string? value)
        => value is null || !value.Contains('\0', StringComparison.Ordinal);

    /// <summary>
    /// Forbids NUL (<c>'\0'</c>) characters in a string property, defaulting to <see cref="ErrorCodes.ValidationNullCharacterNotAllowed"/>.
    /// </summary>
    /// <typeparam name="T">The validated command or query type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="errorCode">Optional custom resource key overriding <see cref="ErrorCodes.ValidationNullCharacterNotAllowed"/>.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string?> NotContainNullChars<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string? errorCode = null)
        => ruleBuilder
            .Must(ContainsNoNullChar)
            .WithLocalizedMessage(errorCode ?? ErrorCodes.ValidationNullCharacterNotAllowed);

    /// <summary>
    /// Applies required, max-length, and no-NUL-character rules to a mandatory text property.
    /// </summary>
    /// <typeparam name="T">The validated command type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="maxLength">The maximum permitted length.</param>
    /// <param name="requiredErrorCode">The resource key used when empty.</param>
    /// <param name="maxLengthErrorCode">The resource key used when exceeding <paramref name="maxLength"/> (receives <paramref name="maxLength"/> as <c>{0}</c>).</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string> ApplyRequiredTextRules<T>(
        this IRuleBuilderInitial<T, string> ruleBuilder,
        int maxLength,
        string requiredErrorCode,
        string maxLengthErrorCode)
        => ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithLocalizedMessage(requiredErrorCode)
            .MaximumLength(maxLength).WithLocalizedMessage(maxLengthErrorCode, maxLength)
            .Must(ContainsNoNullChar).WithLocalizedMessage(ErrorCodes.ValidationNullCharacterNotAllowed);

    /// <summary>
    /// Applies max-length and no-NUL-character rules to an optional text property.
    /// </summary>
    /// <typeparam name="T">The validated command type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="maxLength">The maximum permitted length.</param>
    /// <param name="maxLengthErrorCode">The resource key used when exceeding <paramref name="maxLength"/> (receives <paramref name="maxLength"/> as <c>{0}</c>).</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string?> ApplyOptionalTextRules<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        int maxLength,
        string maxLengthErrorCode)
        => ruleBuilder
            .MaximumLength(maxLength).WithLocalizedMessage(maxLengthErrorCode, maxLength)
            .NotContainNullChars();

    /// <summary>
    /// Applies non-whitespace, max-length, and no-NUL-character rules to an optional text property
    /// that must not be blank when supplied.
    /// </summary>
    /// <typeparam name="T">The validated command type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder.</param>
    /// <param name="maxLength">The maximum permitted length.</param>
    /// <param name="blankErrorCode">The resource key used when empty or whitespace.</param>
    /// <param name="maxLengthErrorCode">The resource key used when exceeding <paramref name="maxLength"/> (receives <paramref name="maxLength"/> as <c>{0}</c>).</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string?> ApplyOptionalNonBlankTextRules<T>(
        this IRuleBuilderInitial<T, string?> ruleBuilder,
        int maxLength,
        string blankErrorCode,
        string maxLengthErrorCode)
        => ruleBuilder
            .Cascade(CascadeMode.Stop)
            .Must(v => !string.IsNullOrWhiteSpace(v)).WithLocalizedMessage(blankErrorCode)
            .MaximumLength(maxLength).WithLocalizedMessage(maxLengthErrorCode, maxLength)
            .NotContainNullChars();

    /// <summary>
    /// Applies standard validation rules for an uploaded image file name (required, no NUL characters, allow-listed extension).
    /// </summary>
    /// <typeparam name="T">The validated command type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder for the file name property.</param>
    /// <param name="nullCharErrorCode">Optional custom resource key for NUL characters.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string> ApplyImageFileNameRules<T>(
        this IRuleBuilderInitial<T, string> ruleBuilder,
        string? nullCharErrorCode = null)
        => ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.OriginalFileNameRequired)
            .Must(ContainsNoNullChar).WithLocalizedMessage(nullCharErrorCode ?? ErrorCodes.ValidationNullCharacterNotAllowed)
            .Must(HasAllowedImageExtension).WithLocalizedMessage(ErrorCodes.ValidationAllowedImageExtensions, AllowedImageExtensionsArg);

    /// <summary>
    /// Applies standard validation rules for a readable, seekable, non-empty upload stream.
    /// </summary>
    /// <typeparam name="T">The validated command type.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder for the stream property.</param>
    /// <param name="nullErrorCode">Optional resource key used when the stream is <see langword="null"/>.</param>
    /// <param name="emptyErrorCode">Optional resource key used when the stream is unreadable, non-seekable, or empty.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, Stream> ApplyNonEmptyStreamRules<T>(
        this IRuleBuilderInitial<T, Stream> ruleBuilder,
        string? nullErrorCode = null,
        string? emptyErrorCode = null)
        => ruleBuilder
            .Cascade(CascadeMode.Stop)
            .NotNull().WithLocalizedMessage(nullErrorCode ?? ErrorCodes.ValidationFileStreamNull)
            .Must(stream => stream is not null && stream.CanRead && stream.CanSeek && stream.Length > 0)
            .WithLocalizedMessage(emptyErrorCode ?? ErrorCodes.FileStreamEmpty);

    private static bool HasAllowedImageExtension(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName) || !ContainsNoNullChar(fileName))
        {
            return false;
        }

        string extension = Path.GetExtension(fileName);
        return !string.IsNullOrEmpty(extension) && FileStorageConstants.AllowedExtensions.Contains(extension);
    }
}
