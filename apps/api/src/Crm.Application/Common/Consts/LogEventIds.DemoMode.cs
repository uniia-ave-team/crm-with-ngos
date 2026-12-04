namespace Crm.Application.Common.Consts;

/// <content>
/// Event identifiers of demo mode, which exists only in the demo branch. They are kept in a file of their own
/// so that merges from main do not touch the main list.
/// </content>
public static partial class LogEventIds
{
    // 99000s: Demo Mode Sandboxes and Demo Data
    public const int DemoModeWriteBlocked = 99001;
    public const int UnguardedDbWriteBlocked = 99002;
    public const int SandboxCreated = 99003;
    public const int SandboxRemoved = 99004;
    public const int SandboxCapacityReached = 99005;
    public const int SandboxCreationRateLimited = 99006;
    public const int SandboxSessionExpired = 99007;
    public const int SandboxTemplatePrepared = 99008;
    public const int SandboxLeftoverDropped = 99009;
    public const int SandboxCleanupFailed = 99010;
    public const int SandboxRemovalFailed = 99011;
    public const int SandboxTemplateRetry = 99012;
    public const int SandboxUploadQuotaExceeded = 99013;
    public const int SandboxRevokedUserRejected = 99014;
    public const int DemoDataAlreadySeeded = 99015;
    public const int SeedingDemoData = 99016;
    public const int DemoNgoCreated = 99017;
    public const int DemoRoleAlreadyExists = 99018;
    public const int DemoRoleCreated = 99019;
    public const int DemoUsersCreated = 99020;
    public const int DemoTableCreated = 99021;
    public const int DemoDataSeeded = 99022;
    public const int DemoUserCustomFieldsAlreadyExist = 99023;
    public const int DemoUserCustomFieldsCreated = 99024;
    public const int DemoProjectCreated = 99025;
}
