using System.Collections.Frozen;
using System.Reflection;

namespace Crm.Domain.Resources;

/// <summary>
/// Maps semantic client-facing error identifiers to sequential resource keys (<c>str00000</c>, <c>str00001</c>, ...)
/// defined in <c>Messages.resx</c>.
/// </summary>
public static class ErrorCodes
{
    /// <summary>An unexpected error occurred while processing your request. Please try again later.</summary>
    public const string UnexpectedServerError = "str00000";

    /// <summary>Entity &apos;{0}&apos; was not found.</summary>
    public const string EntityNotFound = "str00001";

    /// <summary>Entity &apos;{0}&apos; with key &apos;{1}&apos; was not found.</summary>
    public const string EntityNotFoundByKey = "str00002";

    /// <summary>One or more entities of type &apos;{0}&apos; were not found.</summary>
    public const string EntitiesNotFound = "str00003";

    /// <summary>Entities of type &apos;{0}&apos; with keys [{1}] were not found.</summary>
    public const string EntitiesNotFoundByKeys = "str00004";

    /// <summary>Field &apos;{0}&apos; for entity &apos;{1}&apos; was not found or is empty.</summary>
    public const string EntityFieldNotFound = "str00005";

    /// <summary>Entity &apos;{0}&apos; already exists.</summary>
    public const string EntityAlreadyExists = "str00006";

    /// <summary>Entity &apos;{0}&apos; with key &apos;{1}&apos; already exists.</summary>
    public const string EntityAlreadyExistsByKey = "str00007";

    /// <summary>A resource with the same unique value already exists.</summary>
    public const string DatabaseUniqueViolation = "str00008";

    /// <summary>The operation could not be completed because a referenced or dependent resource does not exist or is still in use.</summary>
    public const string DatabaseForeignKeyViolation = "str00009";

    /// <summary>The resource was modified or deleted concurrently.</summary>
    public const string DatabaseConcurrencyConflict = "str00010";

    /// <summary>End date cannot be earlier than start date.</summary>
    public const string InvalidDateRange = "str00011";

    /// <summary>Maintenance window end time must be strictly after start time.</summary>
    public const string InvalidMaintenanceWindow = "str00012";

    /// <summary>Maintenance notice message cannot be empty.</summary>
    public const string MaintenanceNoticeMessageEmpty = "str00013";

    /// <summary>Display order values must be continuous and sequential starting from 0 without gaps.</summary>
    public const string NonSequentialOrder = "str00014";

    /// <summary>Duplicate display order value &apos;{0}&apos; is not allowed.</summary>
    public const string DuplicateDisplayOrderValue = "str00015";

    /// <summary>Cannot exceed the maximum sequential display order limit of {0} items.</summary>
    public const string SequentialOrderLimitExceeded = "str00016";

    /// <summary>The value &apos;{0}&apos; is not valid.</summary>
    public const string InvalidModelValue = "str00017";

    /// <summary>Expected a JSON string token for DateTime.</summary>
    public const string ExpectedJsonStringDateTime = "str00018";

    /// <summary>The value &apos;{0}&apos; is not a valid DateTime.</summary>
    public const string InvalidDateTimeValue = "str00019";

    /// <summary>Invalid email or password.</summary>
    public const string InvalidEmailOrPassword = "str00020";

    /// <summary>Invalid or expired refresh token.</summary>
    public const string InvalidOrExpiredRefreshToken = "str00021";

    /// <summary>Invalid access token.</summary>
    public const string InvalidAccessToken = "str00022";

    /// <summary>Invalid token claims.</summary>
    public const string InvalidTokenClaims = "str00023";

    /// <summary>The user account is deactivated.</summary>
    public const string UserAccountDeactivated = "str00024";

    /// <summary>User ID claim is missing or invalid in the current security context.</summary>
    public const string MissingUserIdSecurityContext = "str00025";

    /// <summary>Invalid or expired invitation token.</summary>
    public const string InvalidOrExpiredInvitationToken = "str00026";

    /// <summary>Invitation token NGO identifier does not match the active organization.</summary>
    public const string InvitationTokenNgoMismatch = "str00027";

    /// <summary>Invalid or expired password reset token.</summary>
    public const string InvalidOrExpiredPasswordResetToken = "str00028";

    /// <summary>A user cannot activate their own account.</summary>
    public const string CannotActivateOwnAccount = "str00029";

    /// <summary>A user cannot deactivate their own account.</summary>
    public const string CannotDeactivateOwnAccount = "str00030";

    /// <summary>Cannot deactivate the user because they are the last system administrator.</summary>
    public const string CannotDeactivateLastAdmin = "str00031";

    /// <summary>Cannot delete the user because they are the last system administrator.</summary>
    public const string CannotDeleteLastAdmin = "str00032";

    /// <summary>Cannot remove the Administrator role from the last active administrator.</summary>
    public const string CannotRemoveLastAdminRole = "str00033";

    /// <summary>User operation &apos;{0}&apos; failed: {1}.</summary>
    public const string UserOperationFailed = "str00034";

    /// <summary>The permission &apos;{0}&apos; does not exist in the system.</summary>
    public const string PermissionDoesNotExist = "str00035";

    /// <summary>Modification of claims for the Administrator role is strictly prohibited.</summary>
    public const string AdminRoleClaimsModificationProhibited = "str00036";

    /// <summary>The system role &apos;{0}&apos; cannot be modified.</summary>
    public const string SystemRoleCannotBeModified = "str00037";

    /// <summary>The system role &apos;{0}&apos; cannot be deleted.</summary>
    public const string SystemRoleCannotBeDeleted = "str00038";

    /// <summary>Cannot delete role &apos;{0}&apos; because it has {1} assigned user(s).</summary>
    public const string RoleCannotBeDeletedAssignedUsers = "str00039";

    /// <summary>Table template with ID &apos;{0}&apos; cannot be modified or deleted because it is a system preset.</summary>
    public const string CannotModifySystemPreset = "str00040";

    /// <summary>Template field name cannot be empty.</summary>
    public const string TemplateFieldNameEmpty = "str00041";

    /// <summary>A field schema must contain at least one field.</summary>
    public const string FieldSchemaEmpty = "str00042";

    /// <summary>Field schema cannot contain duplicate display order (Order) values.</summary>
    public const string DuplicateFieldOrder = "str00043";

    /// <summary>Field schema display order values must be continuous and sequential without gaps.</summary>
    public const string NonSequentialFieldOrder = "str00044";

    /// <summary>Duplicate field ID &apos;{0}&apos; in update request.</summary>
    public const string DuplicateFieldIdInUpdate = "str00045";

    /// <summary>Payload contains unknown field(s): &apos;{0}&apos;.</summary>
    public const string PayloadUnknownFields = "str00046";

    /// <summary>Field &apos;{0}&apos; is required.</summary>
    public const string PayloadFieldRequired = "str00047";

    /// <summary>Field &apos;{0}&apos; is required and cannot be null.</summary>
    public const string PayloadFieldRequiredNotNull = "str00048";

    /// <summary>Field &apos;{0}&apos; has an invalid value type. Expected &apos;String&apos;, but received &apos;{1}&apos;.</summary>
    public const string PayloadFieldInvalidValueType = "str00049";

    /// <summary>The specified neighboring records are no longer adjacent. Please refresh and retry.</summary>
    public const string NeighborsNoLongerAdjacent = "str00050";

    /// <summary>The specified previous record is no longer the last record in the table. Please refresh and retry.</summary>
    public const string PreviousRecordNoLongerLast = "str00051";

    /// <summary>The specified next record is no longer the first record in the table. Please refresh and retry.</summary>
    public const string NextRecordNoLongerFirst = "str00052";

    /// <summary>Previous record ID cannot be an empty GUID.</summary>
    public const string PreviousRecordIdEmptyGuid = "str00053";

    /// <summary>Next record ID cannot be an empty GUID.</summary>
    public const string NextRecordIdEmptyGuid = "str00054";

    /// <summary>Previous and next record IDs cannot be the same.</summary>
    public const string PreviousAndNextRecordIdsSame = "str00055";

    /// <summary>A record cannot reference itself as a neighboring record.</summary>
    public const string RecordCannotReferenceSelfAsNeighbor = "str00056";

    /// <summary>User &apos;{0}&apos; does not have &apos;{1}&apos; permission on project &apos;{2}&apos;.</summary>
    public const string ProjectPermissionDenied = "str00057";

    /// <summary>User with ID &apos;{0}&apos; cannot be assigned to the project: {1}.</summary>
    public const string CannotAssignUserToProject = "str00058";

    /// <summary>User with ID &apos;{0}&apos; cannot be assigned to the task: {1}.</summary>
    public const string CannotAssignUserToTask = "str00059";

    /// <summary>The user does not have access to private project &apos;{0}&apos;.</summary>
    public const string NoPrivateProjectAccess = "str00060";

    /// <summary>Topic with ID &apos;{0}&apos; cannot be deleted because it still contains tasks.</summary>
    public const string CannotDeleteTopicWithTasks = "str00061";

    /// <summary>Topic display order values must be continuous and sequential starting from 0 without gaps.</summary>
    public const string NonSequentialTopicOrder = "str00062";

    /// <summary>Cannot remove or demote the last remaining manager of project &apos;{0}&apos;.</summary>
    public const string CannotRemoveLastProjectManager = "str00063";

    /// <summary>Cannot deactivate or delete user &apos;{0}&apos; because they are the sole active manager of {1} project(s). Transfer project management before proceeding.</summary>
    public const string CannotDeactivateOrDeleteSoleProjectManager = "str00064";

    /// <summary>Only the comment author or a project manager can delete this comment.</summary>
    public const string CommentDeleteForbidden = "str00065";

    /// <summary>Only the comment author can update this comment.</summary>
    public const string CommentUpdateForbidden = "str00066";

    /// <summary>External link URL cannot be empty.</summary>
    public const string ExternalLinkUrlEmpty = "str00067";

    /// <summary>Task cannot have more than {0} attachments.</summary>
    public const string TaskAttachmentLimitExceeded = "str00068";

    /// <summary>Total attachment size for a task cannot exceed {0} bytes.</summary>
    public const string TaskTotalAttachmentSizeExceeded = "str00069";

    /// <summary>The file &apos;{0}&apos; was not found in storage folder &apos;{1}&apos;.</summary>
    public const string StorageFileNotFound = "str00070";

    /// <summary>File storage quota of {0} bytes exceeded. Delete unused files or contact your administrator.</summary>
    public const string StorageQuotaExceeded = "str00071";

    /// <summary>The file content does not match a supported image format.</summary>
    public const string UnsupportedImageFormat = "str00072";

    /// <summary>The specified file identifier is an external URL or invalid, not a local stored file.</summary>
    public const string InvalidLocalFileIdentifier = "str00073";

    /// <summary>Path traversal attempt detected in file name.</summary>
    public const string PathTraversalInFileName = "str00074";

    /// <summary>Path traversal attempt detected in folder name.</summary>
    public const string PathTraversalInFolderName = "str00075";

    /// <summary>File stream cannot be empty.</summary>
    public const string FileStreamEmpty = "str00076";

    /// <summary>Original file name is required.</summary>
    public const string OriginalFileNameRequired = "str00077";

    /// <summary>An unknown failure has occurred.</summary>
    public const string IdentityDefaultError = "str00078";

    /// <summary>Optimistic concurrency failure, object has been modified.</summary>
    public const string IdentityConcurrencyFailure = "str00079";

    /// <summary>Incorrect password.</summary>
    public const string IdentityPasswordMismatch = "str00080";

    /// <summary>Invalid token.</summary>
    public const string IdentityInvalidToken = "str00081";

    /// <summary>A user with this login already exists.</summary>
    public const string IdentityLoginAlreadyAssociated = "str00082";

    /// <summary>Username &apos;{0}&apos; is invalid, can only contain letters or digits.</summary>
    public const string IdentityInvalidUserName = "str00083";

    /// <summary>Email &apos;{0}&apos; is invalid.</summary>
    public const string IdentityInvalidEmail = "str00084";

    /// <summary>Username &apos;{0}&apos; is already taken.</summary>
    public const string IdentityDuplicateUserName = "str00085";

    /// <summary>Email &apos;{0}&apos; is already taken.</summary>
    public const string IdentityDuplicateEmail = "str00086";

    /// <summary>Role name &apos;{0}&apos; is invalid.</summary>
    public const string IdentityInvalidRoleName = "str00087";

    /// <summary>Role name &apos;{0}&apos; is already taken.</summary>
    public const string IdentityDuplicateRoleName = "str00088";

    /// <summary>User already has a password set.</summary>
    public const string IdentityUserAlreadyHasPassword = "str00089";

    /// <summary>Lockout is not enabled for this user.</summary>
    public const string IdentityUserLockoutNotEnabled = "str00090";

    /// <summary>User already in role &apos;{0}&apos;.</summary>
    public const string IdentityUserAlreadyInRole = "str00091";

    /// <summary>User is not in role &apos;{0}&apos;.</summary>
    public const string IdentityUserNotInRole = "str00092";

    /// <summary>Passwords must be at least {0} characters.</summary>
    public const string IdentityPasswordTooShort = "str00093";

    /// <summary>Passwords must have at least one non alphanumeric character.</summary>
    public const string IdentityPasswordRequiresNonAlphanumeric = "str00094";

    /// <summary>Passwords must have at least one digit (&apos;0&apos;-&apos;9&apos;).</summary>
    public const string IdentityPasswordRequiresDigit = "str00095";

    /// <summary>Passwords must have at least one lowercase (&apos;a&apos;-&apos;z&apos;).</summary>
    public const string IdentityPasswordRequiresLower = "str00096";

    /// <summary>Passwords must have at least one uppercase (&apos;A&apos;-&apos;Z&apos;).</summary>
    public const string IdentityPasswordRequiresUpper = "str00097";

    /// <summary>Passwords must use at least {0} different characters.</summary>
    public const string IdentityPasswordRequiresUniqueChars = "str00098";

    /// <summary>Identifier is required.</summary>
    public const string ValidationIdentifierRequired = "str00099";

    /// <summary>Value cannot contain null characters.</summary>
    public const string ValidationNullCharacterNotAllowed = "str00100";

    /// <summary>Invalid file extension. Allowed extensions are: {0}.</summary>
    public const string ValidationAllowedImageExtensions = "str00101";

    /// <summary>File stream cannot be null.</summary>
    public const string ValidationFileStreamNull = "str00102";

    /// <summary>Page number must be greater than or equal to {0}.</summary>
    public const string ValidationPageNumberMin = "str00103";

    /// <summary>Page size must be between {0} and {1}.</summary>
    public const string ValidationPageSizeRange = "str00104";

    /// <summary>Order by field must not exceed {0} characters.</summary>
    public const string ValidationOrderByMaxLength = "str00105";

    /// <summary>Sort order must be either &apos;{0}&apos; or &apos;{1}&apos;.</summary>
    public const string ValidationSortOrderInvalid = "str00106";

    /// <summary>Search term must not exceed {0} characters.</summary>
    public const string ValidationSearchTermMaxLength = "str00107";

    /// <summary>Search term must be at least {0} characters long.</summary>
    public const string ValidationSearchTermMinLength = "str00108";

    /// <summary>OrderBy must be one of the following: {0}.</summary>
    public const string ValidationOrderByAllowedValues = "str00109";

    /// <summary>Field name is required.</summary>
    public const string ValidationFieldNameRequired = "str00110";

    /// <summary>Field name must not exceed {0} characters.</summary>
    public const string ValidationFieldNameMaxLength = "str00111";

    /// <summary>Field collection cannot be null.</summary>
    public const string ValidationFieldCollectionNull = "str00112";

    /// <summary>Field item cannot be null.</summary>
    public const string ValidationFieldItemNull = "str00113";

    /// <summary>Schema cannot contain more than {0} fields.</summary>
    public const string ValidationSchemaMaxFields = "str00114";

    /// <summary>Field display orders must be unique within the schema.</summary>
    public const string ValidationFieldOrdersUnique = "str00115";

    /// <summary>Field display orders must form a contiguous 0-based sequence.</summary>
    public const string ValidationFieldOrdersSequential = "str00116";

    /// <summary>Field ID cannot be an empty GUID when provided.</summary>
    public const string ValidationFieldIdEmptyGuid = "str00117";

    /// <summary>Field IDs must be unique within the schema.</summary>
    public const string ValidationFieldIdsUnique = "str00118";

    /// <summary>At least one field is required.</summary>
    public const string ValidationAtLeastOneFieldRequired = "str00119";

    /// <summary>Table ID is required.</summary>
    public const string ValidationTableIdRequired = "str00120";

    /// <summary>Table name is required.</summary>
    public const string ValidationTableNameRequired = "str00121";

    /// <summary>Table name must not exceed {0} characters.</summary>
    public const string ValidationTableNameMaxLength = "str00122";

    /// <summary>Description must not exceed {0} characters.</summary>
    public const string ValidationDescriptionMaxLength = "str00123";

    /// <summary>Source template ID is required.</summary>
    public const string ValidationSourceTemplateIdRequired = "str00124";

    /// <summary>Template ID is required.</summary>
    public const string ValidationTemplateIdRequired = "str00125";

    /// <summary>Template name is required.</summary>
    public const string ValidationTemplateNameRequired = "str00126";

    /// <summary>Template name must not exceed {0} characters.</summary>
    public const string ValidationTemplateNameMaxLength = "str00127";

    /// <summary>Custom record ID is required.</summary>
    public const string ValidationCustomRecordIdRequired = "str00128";

    /// <summary>Record data payload is required.</summary>
    public const string ValidationRecordDataPayloadRequired = "str00129";

    /// <summary>Record data payload cannot contain more than {0} fields.</summary>
    public const string ValidationRecordDataMaxFields = "str00130";

    /// <summary>Record data string values must not exceed {0} characters.</summary>
    public const string ValidationRecordDataMaxStringLength = "str00131";

    /// <summary>Previous record ID cannot reference the record itself.</summary>
    public const string ValidationPreviousRecordSelfReference = "str00132";

    /// <summary>Next record ID cannot reference the record itself.</summary>
    public const string ValidationNextRecordSelfReference = "str00133";

    /// <summary>NGO name is required.</summary>
    public const string ValidationNgoNameRequired = "str00134";

    /// <summary>NGO name must not exceed {0} characters.</summary>
    public const string ValidationNgoNameMaxLength = "str00135";

    /// <summary>Login page image ID is required.</summary>
    public const string ValidationLoginPageImageIdRequired = "str00136";

    /// <summary>Role ID is required.</summary>
    public const string ValidationRoleIdRequired = "str00137";

    /// <summary>Role name is required.</summary>
    public const string ValidationRoleNameRequired = "str00138";

    /// <summary>Role name must not exceed {0} characters.</summary>
    public const string ValidationRoleNameMaxLength = "str00139";

    /// <summary>Feminitive name cannot be empty or whitespace when provided.</summary>
    public const string ValidationFeminitiveNameNotBlank = "str00140";

    /// <summary>Feminitive name must not exceed {0} characters.</summary>
    public const string ValidationFeminitiveNameMaxLength = "str00141";

    /// <summary>Plural name cannot be empty or whitespace when provided.</summary>
    public const string ValidationPluralNameNotBlank = "str00142";

    /// <summary>Plural name must not exceed {0} characters.</summary>
    public const string ValidationPluralNameMaxLength = "str00143";

    /// <summary>Claim value is required.</summary>
    public const string ValidationClaimValueRequired = "str00144";

    /// <summary>The specified permission claim does not exist in the system.</summary>
    public const string ValidationClaimDoesNotExist = "str00145";

    /// <summary>User ID is required.</summary>
    public const string ValidationUserIdRequired = "str00146";

    /// <summary>CreatedBy user ID must not be empty.</summary>
    public const string ValidationCreatedByUserIdNotEmpty = "str00147";

    /// <summary>First name is required.</summary>
    public const string ValidationFirstNameRequired = "str00148";

    /// <summary>First name must not exceed {0} characters.</summary>
    public const string ValidationFirstNameMaxLength = "str00149";

    /// <summary>Last name is required.</summary>
    public const string ValidationLastNameRequired = "str00150";

    /// <summary>Last name must not exceed {0} characters.</summary>
    public const string ValidationLastNameMaxLength = "str00151";

    /// <summary>Patronymic must not exceed {0} characters.</summary>
    public const string ValidationPatronymicMaxLength = "str00152";

    /// <summary>Phone number must not exceed {0} characters.</summary>
    public const string ValidationPhoneNumberMaxLength = "str00153";

    /// <summary>Country must not exceed {0} characters.</summary>
    public const string ValidationCountryMaxLength = "str00154";

    /// <summary>Emergency contact must not exceed {0} characters.</summary>
    public const string ValidationEmergencyContactMaxLength = "str00155";

    /// <summary>Preferred language must not exceed {0} characters.</summary>
    public const string ValidationPreferredLanguageMaxLength = "str00156";

    /// <summary>Pronouns must not exceed {0} characters.</summary>
    public const string ValidationPronounsMaxLength = "str00157";

    /// <summary>Invalid pronoun category value.</summary>
    public const string ValidationInvalidPronounCategory = "str00158";

    /// <summary>Email address is required.</summary>
    public const string ValidationEmailRequired = "str00159";

    /// <summary>A valid email address is required.</summary>
    public const string ValidationEmailInvalid = "str00160";

    /// <summary>Email address must not exceed {0} characters.</summary>
    public const string ValidationEmailMaxLength = "str00161";

    /// <summary>Password is required.</summary>
    public const string ValidationPasswordRequired = "str00162";

    /// <summary>Current password is required.</summary>
    public const string ValidationCurrentPasswordRequired = "str00163";

    /// <summary>Confirm password is required.</summary>
    public const string ValidationConfirmPasswordRequired = "str00164";

    /// <summary>Passwords do not match.</summary>
    public const string ValidationPasswordsDoNotMatch = "str00165";

    /// <summary>New password must be different from the current password.</summary>
    public const string ValidationNewPasswordMustDiffer = "str00166";

    /// <summary>Password must be at least {0} characters long.</summary>
    public const string ValidationPasswordMinLength = "str00167";

    /// <summary>Password must not exceed {0} characters.</summary>
    public const string ValidationPasswordMaxLength = "str00168";

    /// <summary>Password must contain at least one digit.</summary>
    public const string ValidationPasswordRequireDigit = "str00169";

    /// <summary>Password must contain at least one uppercase letter.</summary>
    public const string ValidationPasswordRequireUppercase = "str00170";

    /// <summary>Password must contain at least one lowercase letter.</summary>
    public const string ValidationPasswordRequireLowercase = "str00171";

    /// <summary>Password must contain at least one non-alphanumeric character.</summary>
    public const string ValidationPasswordRequireNonAlphanumeric = "str00172";

    /// <summary>Registration token is required.</summary>
    public const string ValidationRegistrationTokenRequired = "str00173";

    /// <summary>Invitation token is required.</summary>
    public const string ValidationInvitationTokenRequired = "str00174";

    /// <summary>Password reset token is required.</summary>
    public const string ValidationPasswordResetTokenRequired = "str00175";

    /// <summary>Access token is required.</summary>
    public const string ValidationAccessTokenRequired = "str00176";

    /// <summary>Refresh token is required.</summary>
    public const string ValidationRefreshTokenRequired = "str00177";

    /// <summary>Action token ID is required.</summary>
    public const string ValidationActionTokenIdRequired = "str00178";

    /// <summary>Invalid action token type.</summary>
    public const string ValidationInvalidActionTokenType = "str00179";

    /// <summary>Role IDs collection cannot be null.</summary>
    public const string ValidationRoleIdsCollectionNull = "str00180";

    /// <summary>At least one Role ID is required.</summary>
    public const string ValidationAtLeastOneRoleIdRequired = "str00181";

    /// <summary>OrderBy property &apos;{0}&apos; is invalid. Allowed values are: {1}.</summary>
    public const string ValidationOrderByPropertyInvalidAllowed = "str00182";

    /// <summary>OrderBy property &apos;{0}&apos; is invalid. Provide a standard user sort field or a valid custom field ID.</summary>
    public const string ValidationUsersOrderByInvalid = "str00183";

    /// <summary>Project ID is required.</summary>
    public const string ValidationProjectIdRequired = "str00184";

    /// <summary>Task ID is required.</summary>
    public const string ValidationTaskIdRequired = "str00185";

    /// <summary>Topic ID is required.</summary>
    public const string ValidationTopicIdRequired = "str00186";

    /// <summary>Tag ID is required.</summary>
    public const string ValidationTagIdRequired = "str00187";

    /// <summary>Comment ID is required.</summary>
    public const string ValidationCommentIdRequired = "str00188";

    /// <summary>Attachment ID is required.</summary>
    public const string ValidationAttachmentIdRequired = "str00189";

    /// <summary>Project title is required.</summary>
    public const string ValidationProjectTitleRequired = "str00190";

    /// <summary>Project title must not exceed {0} characters.</summary>
    public const string ValidationProjectTitleMaxLength = "str00191";

    /// <summary>Project description must not exceed {0} characters.</summary>
    public const string ValidationProjectDescriptionMaxLength = "str00192";

    /// <summary>Role title must not exceed {0} characters.</summary>
    public const string ValidationProjectRoleTitleMaxLength = "str00193";

    /// <summary>Invalid project visibility value.</summary>
    public const string ValidationInvalidProjectVisibility = "str00194";

    /// <summary>Invalid project claim value.</summary>
    public const string ValidationInvalidProjectClaim = "str00195";

    /// <summary>Tag title is required.</summary>
    public const string ValidationTagTitleRequired = "str00196";

    /// <summary>Tag title must not exceed {0} characters.</summary>
    public const string ValidationTagTitleMaxLength = "str00197";

    /// <summary>Topic title is required.</summary>
    public const string ValidationTopicTitleRequired = "str00198";

    /// <summary>Topic title must not exceed {0} characters.</summary>
    public const string ValidationTopicTitleMaxLength = "str00199";

    /// <summary>Task title is required.</summary>
    public const string ValidationTaskTitleRequired = "str00200";

    /// <summary>Task title must not exceed {0} characters.</summary>
    public const string ValidationTaskTitleMaxLength = "str00201";

    /// <summary>Task description must not exceed {0} characters.</summary>
    public const string ValidationTaskDescriptionMaxLength = "str00202";

    /// <summary>Invalid task status.</summary>
    public const string ValidationInvalidTaskStatus = "str00203";

    /// <summary>Invalid task priority.</summary>
    public const string ValidationInvalidTaskPriority = "str00204";

    /// <summary>Start date is required.</summary>
    public const string ValidationStartDateRequired = "str00205";

    /// <summary>Filter must be &apos;{0}&apos; when specified.</summary>
    public const string ValidationTaskFilterInvalid = "str00206";

    /// <summary>Comment content is required.</summary>
    public const string ValidationCommentContentRequired = "str00207";

    /// <summary>Comment content must not exceed {0} characters.</summary>
    public const string ValidationCommentContentMaxLength = "str00208";

    /// <summary>Task cannot have more than {0} external links.</summary>
    public const string ValidationExternalLinksMaxCount = "str00209";

    /// <summary>Each external link must have a valid HTTP or HTTPS URL (up to {0} characters) and an optional title (up to {1} characters).</summary>
    public const string ValidationExternalLinkInvalid = "str00210";

    /// <summary>Task metadata cannot contain more than {0} properties.</summary>
    public const string ValidationMetadataMaxProperties = "str00211";

    /// <summary>Task metadata keys must be non-empty (up to {0} characters) and nesting depth must not exceed {1}.</summary>
    public const string ValidationMetadataInvalidStructure = "str00212";

    /// <summary>Task metadata serialized size must not exceed {0} characters.</summary>
    public const string ValidationMetadataMaxSerializedChars = "str00213";

    /// <summary>File name is required.</summary>
    public const string ValidationAttachmentFileNameRequired = "str00214";

    /// <summary>File name must not exceed {0} characters.</summary>
    public const string ValidationAttachmentFileNameMaxLength = "str00215";

    /// <summary>Content type must not exceed {0} characters.</summary>
    public const string ValidationAttachmentContentTypeMaxLength = "str00216";

    /// <summary>Unsupported or disallowed file extension.</summary>
    public const string ValidationUnsupportedAttachmentExtension = "str00217";

    /// <summary>File content type does not match the allowed MIME types for the uploaded file extension.</summary>
    public const string ValidationAttachmentContentTypeMismatch = "str00218";

    /// <summary>Uploaded file cannot be empty.</summary>
    public const string ValidationAttachmentFileEmpty = "str00219";

    /// <summary>File size must not exceed {0} bytes.</summary>
    public const string ValidationAttachmentFileSizeMaxBytes = "str00220";

    /// <summary>The user does not have permission to view projects.</summary>
    public const string UserLacksProjectAccess = "str00221";

    /// <summary>The user does not have permission to view tasks.</summary>
    public const string UserLacksTaskAccess = "str00222";

    /// <summary>Field names must be unique within the schema.</summary>
    public const string ValidationFieldNamesUnique = "str00223";

    /// <summary>OrderBy property &apos;{0}&apos; is invalid.</summary>
    public const string ValidationOrderByPropertyInvalid = "str00224";

    private static readonly Lazy<FrozenDictionary<string, string>> SemanticNamesByResourceKey = new(
        BuildSemanticNamesMap,
        LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Resolves the stable, culture-independent semantic identifier (constant name, for example
    /// <c>EntityNotFoundByKey</c> or <c>IdentityInvalidToken</c>) for a sequential resource key (<c>str00000</c>, ...).
    /// </summary>
    /// <param name="resourceKey">The sequential resource key from <see cref="ErrorCodes"/>.</param>
    /// <returns>The semantic error code name if recognized; otherwise, <see langword="null"/>.</returns>
    public static string? TryGetSemanticName(string? resourceKey)
        => string.IsNullOrWhiteSpace(resourceKey)
            ? null
            : SemanticNamesByResourceKey.Value.GetValueOrDefault(resourceKey);

    /// <summary>
    /// Resolves the primary semantic error code and any distinct nested semantic error codes
    /// (for example, individual Identity errors inside a composite <see cref="LocalizedMessageList"/>)
    /// carried by <paramref name="message"/>.
    /// </summary>
    /// <param name="message">The localizable message payload to inspect.</param>
    /// <returns>A tuple containing the primary semantic code (if recognized) and any distinct nested semantic codes.</returns>
    public static (string? Code, string[] NestedCodes) ResolveSemanticCodes(LocalizedMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        string? code = TryGetSemanticName(message.Code);
        string[] nestedCodes =
        [
            .. message.Args
                .SelectMany(ExtractMessageCodes)
                .Select(TryGetSemanticName)
                .OfType<string>()
                .Distinct(StringComparer.Ordinal),
        ];

        return (code, nestedCodes);
    }

    private static IEnumerable<string> ExtractMessageCodes(object? arg) => arg switch
    {
        LocalizedMessageList list => list.Items.Select(static item => item.Code),
        LocalizedMessage nested => [nested.Code],
        _ => [],
    };

    private static FrozenDictionary<string, string> BuildSemanticNamesMap()
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (FieldInfo field in typeof(ErrorCodes).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
        {
            if (field is { IsLiteral: true, IsInitOnly: false }
                && field.FieldType == typeof(string)
                && field.GetRawConstantValue() is string resourceKey)
            {
                map[resourceKey] = field.Name;
            }
        }

        return map.ToFrozenDictionary(StringComparer.Ordinal);
    }
}
