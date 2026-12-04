using Crm.Application.Common.Validators;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Projects.Validators;

/// <summary>
/// Provides shared FluentValidation rule builder extensions for project, member, tag, and topic commands.
/// </summary>
internal static class ProjectValidationRuleExtensions
{
    /// <summary>
    /// Applies standard validation rules for a project title.
    /// </summary>
    /// <typeparam name="T">The command type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder for the project title property.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string> ValidProjectTitle<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
        => ruleBuilder.ApplyRequiredTextRules(
            ProjectValidationConstants.MaxTitleLength,
            ErrorCodes.ValidationProjectTitleRequired,
            ErrorCodes.ValidationProjectTitleMaxLength);

    /// <summary>
    /// Applies standard validation rules for an optional project description.
    /// </summary>
    /// <typeparam name="T">The command type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder for the project description property.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string?> ValidProjectDescription<T>(
        this IRuleBuilder<T, string?> ruleBuilder)
        => ruleBuilder.ApplyOptionalTextRules(
            ProjectValidationConstants.MaxDescriptionLength,
            ErrorCodes.ValidationProjectDescriptionMaxLength);

    /// <summary>
    /// Applies standard validation rules for a project member's optional custom functional role title.
    /// </summary>
    /// <typeparam name="T">The command type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder for the role title property.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string?> ValidProjectRoleTitle<T>(
        this IRuleBuilder<T, string?> ruleBuilder)
        => ruleBuilder.ApplyOptionalTextRules(
            ProjectValidationConstants.MaxRoleTitleLength,
            ErrorCodes.ValidationProjectRoleTitleMaxLength);

    /// <summary>
    /// Applies standard validation rules for a project-scoped tag title.
    /// </summary>
    /// <typeparam name="T">The command type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder for the tag title property.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string> ValidTagTitle<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
        => ruleBuilder.ApplyRequiredTextRules(
            ProjectValidationConstants.MaxTagTitleLength,
            ErrorCodes.ValidationTagTitleRequired,
            ErrorCodes.ValidationTagTitleMaxLength);

    /// <summary>
    /// Applies standard validation rules for a board topic title.
    /// </summary>
    /// <typeparam name="T">The command type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder for the topic title property.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string> ValidTopicTitle<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
        => ruleBuilder.ApplyRequiredTextRules(
            ProjectValidationConstants.MaxTopicTitleLength,
            ErrorCodes.ValidationTopicTitleRequired,
            ErrorCodes.ValidationTopicTitleMaxLength);
}
