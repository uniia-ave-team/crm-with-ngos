using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Common.Validators;

/// <summary>
/// Provides FluentValidation rule builder extensions that attach localizable resource codes
/// to <see cref="FluentValidation.Results.ValidationFailure"/> instances while keeping
/// <see cref="FluentValidation.Results.ValidationFailure.ErrorMessage"/> in the default neutral resource culture for server logs.
/// </summary>
public static class LocalizedValidationExtensions
{
    /// <summary>
    /// Attaches a localizable resource code and optional format arguments to the current validation rule.
    /// </summary>
    /// <typeparam name="T">The validated request type.</typeparam>
    /// <typeparam name="TProperty">The validated property type.</typeparam>
    /// <param name="rule">The FluentValidation rule builder options.</param>
    /// <param name="errorCode">The sequential resource key in <c>Messages.resx</c>.</param>
    /// <param name="args">Optional format arguments substituted into the localized template.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty> WithLocalizedMessage<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        string errorCode,
        params object?[] args)
    {
        ArgumentNullException.ThrowIfNull(rule);

        var localized = LocalizedMessage.Create(errorCode, args);
        return rule
            .WithMessage(ErrorMessageResolver.FormatDefault(localized))
            .WithErrorCode(errorCode)
            .WithState(_ => localized);
    }

    /// <summary>
    /// Attaches a localizable resource code with format arguments resolved dynamically from the validated instance.
    /// </summary>
    /// <typeparam name="T">The validated request type.</typeparam>
    /// <typeparam name="TProperty">The validated property type.</typeparam>
    /// <param name="rule">The FluentValidation rule builder options.</param>
    /// <param name="errorCode">The sequential resource key in <c>Messages.resx</c>.</param>
    /// <param name="argsFactory">A factory returning format arguments for the validated instance.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, TProperty> WithLocalizedMessage<T, TProperty>(
        this IRuleBuilderOptions<T, TProperty> rule,
        string errorCode,
        Func<T, object?[]> argsFactory)
    {
        ArgumentNullException.ThrowIfNull(rule);
        ArgumentNullException.ThrowIfNull(argsFactory);

        return rule
            .WithMessage(instance => ErrorMessageResolver.FormatDefault(errorCode, argsFactory(instance)))
            .WithErrorCode(errorCode)
            .WithState(instance => LocalizedMessage.Create(errorCode, argsFactory(instance)));
    }
}
