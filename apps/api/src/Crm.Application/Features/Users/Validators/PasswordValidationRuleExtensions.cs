using Crm.Application.Common.Validators;
using Crm.Application.Dtos.Common;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides shared FluentValidation password complexity rule extensions.
/// </summary>
public static class PasswordValidationRuleExtensions
{
    /// <summary>
    /// The maximum allowed length for a user password.
    /// </summary>
    public const int MaxPasswordLength = 128;

    /// <summary>
    /// Applies standard password presence, length, and configured complexity rules to the string rule builder.
    /// </summary>
    /// <typeparam name="T">The type of the command or model being validated.</typeparam>
    /// <param name="ruleBuilder">The FluentValidation rule builder for the password property.</param>
    /// <param name="options">The configured identity password complexity options.</param>
    /// <returns>The configured rule builder options for further chaining.</returns>
    public static IRuleBuilderOptions<T, string> ApplyPasswordRules<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        IdentityOptionsDto options)
    {
        var builder = ruleBuilder
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationPasswordRequired)
            .MinimumLength(options.RequiredLength)
            .WithLocalizedMessage(ErrorCodes.ValidationPasswordMinLength, options.RequiredLength)
            .MaximumLength(MaxPasswordLength)
            .WithLocalizedMessage(ErrorCodes.ValidationPasswordMaxLength, MaxPasswordLength);

        if (options.RequireDigit)
        {
            builder = builder
                .Matches("[0-9]").WithLocalizedMessage(ErrorCodes.ValidationPasswordRequireDigit);
        }

        if (options.RequireUppercase)
        {
            builder = builder
                .Matches("[A-Z]").WithLocalizedMessage(ErrorCodes.ValidationPasswordRequireUppercase);
        }

        if (options.RequireLowercase)
        {
            builder = builder
                .Matches("[a-z]").WithLocalizedMessage(ErrorCodes.ValidationPasswordRequireLowercase);
        }

        if (options.RequireNonAlphanumeric)
        {
            builder = builder
                .Matches("[^a-zA-Z0-9]").WithLocalizedMessage(ErrorCodes.ValidationPasswordRequireNonAlphanumeric);
        }

        return builder;
    }
}
