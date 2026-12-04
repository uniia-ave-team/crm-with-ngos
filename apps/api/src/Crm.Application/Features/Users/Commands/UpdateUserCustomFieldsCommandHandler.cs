using Crm.Application.Common.Consts;
using Crm.Application.Features.Users.Extensions;
using Crm.Application.Interfaces;
using Crm.Domain.Enums;
using Crm.Domain.Interfaces.Repositories;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Crm.Application.Features.Users.Commands;

/// <summary>
/// Handles <see cref="UpdateUserCustomFieldsCommand"/> to lock the target user row, merge only the provided custom field
/// values onto the latest persisted payload against the editable <see cref="Domain.Entities.UserCustomField"/> schema,
/// preserve untouched fields (including protected private fields for non-privileged editors), and persist the aligned payload.
/// </summary>
public sealed partial class UpdateUserCustomFieldsCommandHandler(
    IUserRepository userRepository,
    IUserCustomFieldRepository userCustomFieldRepository,
    IPermissionService permissionService,
    IHtmlSanitizerService htmlSanitizer,
    ILogger<UpdateUserCustomFieldsCommandHandler> logger) : ICommandHandler<UpdateUserCustomFieldsCommand>
{
    /// <inheritdoc />
    public async ValueTask<Unit> Handle(UpdateUserCustomFieldsCommand command, CancellationToken cancellationToken)
    {
        LogUpdatingUserCustomFields(logger, command.UserId);

        await userRepository.LockForUpdateAsync(command.UserId, cancellationToken);
        var user = await userRepository.GetForUpdateAsync(command.UserId, cancellationToken);
        var schemaFields = await userCustomFieldRepository.GetAllOrderedAsync(cancellationToken);

        bool isSelf = command.TargetCurrentUser || command.CurrentUserId == command.UserId;
        bool hasPrivateFields = schemaFields.Any(f => !f.IsPublic);
        bool canEditPrivate = isSelf
            || !hasPrivateFields
            || await permissionService.HasAccessAsync(
                command.CurrentUserRoleIds,
                cancellationToken,
                AccessRight.ViewCustomFields);

        var sanitizedData = htmlSanitizer.SanitizeJsonObjectValues(command.Data);
        user.CustomFields = sanitizedData.ValidateAndMergeCustomFields(
            user.CustomFields,
            schemaFields,
            canEditPrivate);

        LogUserCustomFieldsUpdatedSuccessfully(logger, user.Id);

        return Unit.Value;
    }

    [LoggerMessage(EventId = LogEventIds.UpdatingUserCustomFields, Level = LogLevel.Information, Message = "Initiating custom fields update for user ID: {UserId}")]
    private static partial void LogUpdatingUserCustomFields(ILogger logger, Guid userId);

    [LoggerMessage(EventId = LogEventIds.UserCustomFieldsUpdatedSuccessfully, Level = LogLevel.Information, Message = "Successfully updated custom fields for user ID: {UserId}")]
    private static partial void LogUserCustomFieldsUpdatedSuccessfully(ILogger logger, Guid userId);
}
