using System.Text.Json.Nodes;
using Crm.Application.Common.Validators;
using Crm.Application.Dtos.Tasks;
using Crm.Domain.Constants.Validation;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Tasks.Validators;

/// <summary>
/// Provides shared FluentValidation rule builder extensions for task and task comment commands.
/// </summary>
internal static class TaskValidationRuleExtensions
{
    private const int RootMetadataDepth = 1;

    /// <summary>
    /// Applies standard validation rules for a task title.
    /// </summary>
    /// <typeparam name="T">The command type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder for the task title property.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string> ValidTaskTitle<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
        => ruleBuilder.ApplyRequiredTextRules(
            TaskValidationConstants.MaxTitleLength,
            ErrorCodes.ValidationTaskTitleRequired,
            ErrorCodes.ValidationTaskTitleMaxLength);

    /// <summary>
    /// Applies standard validation rules for an optional task description.
    /// </summary>
    /// <typeparam name="T">The command type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder for the task description property.</param>
    /// <param name="selector">A function retrieving the description value from the command.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string?> ValidTaskDescription<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        Func<T, string?> selector)
        => ruleBuilder
            .ApplyOptionalTextRules(
                TaskValidationConstants.MaxDescriptionLength,
                ErrorCodes.ValidationTaskDescriptionMaxLength)
            .When(x => !string.IsNullOrEmpty(selector(x)));

    /// <summary>
    /// Applies standard validation rules for a task comment content.
    /// </summary>
    /// <typeparam name="T">The command type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder for the comment content property.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, string> ValidTaskCommentContent<T>(this IRuleBuilderInitial<T, string> ruleBuilder)
        => ruleBuilder.ApplyRequiredTextRules(
            TaskValidationConstants.MaxCommentContentLength,
            ErrorCodes.ValidationCommentContentRequired,
            ErrorCodes.ValidationCommentContentMaxLength);

    /// <summary>
    /// Applies validation rules for an optional collection of external links attached to a task.
    /// </summary>
    /// <typeparam name="T">The command type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder for the external links collection.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, IReadOnlyList<TaskExternalLinkDto>?> ValidTaskExternalLinks<T>(
        this IRuleBuilder<T, IReadOnlyList<TaskExternalLinkDto>?> ruleBuilder)
        => ruleBuilder
            .Must(links => links is null || links.Count <= TaskValidationConstants.MaxExternalLinksCount)
            .WithLocalizedMessage(ErrorCodes.ValidationExternalLinksMaxCount, TaskValidationConstants.MaxExternalLinksCount)
            .Must(links => links is null || links.All(IsValidExternalLink))
            .WithLocalizedMessage(
                ErrorCodes.ValidationExternalLinkInvalid,
                TaskValidationConstants.MaxExternalLinkUrlLength,
                TaskValidationConstants.MaxExternalLinkTitleLength);

    /// <summary>
    /// Applies validation rules for an optional JSON metadata payload attached to a task.
    /// </summary>
    /// <typeparam name="T">The command type being validated.</typeparam>
    /// <param name="ruleBuilder">The rule builder for the metadata JSON object.</param>
    /// <returns>The configured rule builder options.</returns>
    public static IRuleBuilderOptions<T, JsonObject?> ValidTaskMetadata<T>(
        this IRuleBuilder<T, JsonObject?> ruleBuilder)
        => ruleBuilder
            .Must(metadata => metadata is null || metadata.Count <= TaskValidationConstants.MaxMetadataProperties)
            .WithLocalizedMessage(ErrorCodes.ValidationMetadataMaxProperties, TaskValidationConstants.MaxMetadataProperties)
            .Must(metadata => metadata is null || IsValidMetadataStructure(metadata, RootMetadataDepth))
            .WithLocalizedMessage(
                ErrorCodes.ValidationMetadataInvalidStructure,
                TaskValidationConstants.MaxMetadataKeyLength,
                TaskValidationConstants.MaxMetadataDepth)
            .Must(metadata => metadata is null || metadata.ToJsonString().Length <= TaskValidationConstants.MaxMetadataSerializedChars)
            .WithLocalizedMessage(ErrorCodes.ValidationMetadataMaxSerializedChars, TaskValidationConstants.MaxMetadataSerializedChars);

    private static bool IsValidExternalLink(TaskExternalLinkDto? link)
    {
        if (link is null
            || string.IsNullOrWhiteSpace(link.Url)
            || !CommonValidationExtensions.ContainsNoNullChar(link.Url)
            || !CommonValidationExtensions.ContainsNoNullChar(link.Title))
        {
            return false;
        }

        string trimmedUrl = link.Url.Trim();
        return trimmedUrl.Length <= TaskValidationConstants.MaxExternalLinkUrlLength
            && Uri.TryCreate(trimmedUrl, UriKind.Absolute, out Uri? uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && (link.Title is null || link.Title.Trim().Length <= TaskValidationConstants.MaxExternalLinkTitleLength);
    }

    private static bool IsValidMetadataStructure(JsonNode? node, int currentDepth)
    {
        if (node is null)
        {
            return true;
        }

        if (currentDepth > TaskValidationConstants.MaxMetadataDepth)
        {
            return false;
        }

        switch (node)
        {
            case JsonObject obj:
                foreach (KeyValuePair<string, JsonNode?> entry in obj)
                {
                    if (string.IsNullOrWhiteSpace(entry.Key)
                        || entry.Key.Length > TaskValidationConstants.MaxMetadataKeyLength
                        || !CommonValidationExtensions.ContainsNoNullChar(entry.Key))
                    {
                        return false;
                    }

                    if (!IsValidMetadataValue(entry.Value, currentDepth))
                    {
                        return false;
                    }
                }

                return true;

            case JsonArray array:
                foreach (JsonNode? item in array)
                {
                    if (!IsValidMetadataValue(item, currentDepth))
                    {
                        return false;
                    }
                }

                return true;

            case JsonValue value:
                return !value.TryGetValue(out string? str) || CommonValidationExtensions.ContainsNoNullChar(str);

            default:
                return true;
        }
    }

    private static bool IsValidMetadataValue(JsonNode? value, int currentDepth)
        => value switch
        {
            JsonObject or JsonArray => IsValidMetadataStructure(value, currentDepth + 1),
            JsonValue scalar => !scalar.TryGetValue(out string? str) || CommonValidationExtensions.ContainsNoNullChar(str),
            _ => true,
        };
}
