using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using Crm.Application.Common.Consts;
using Crm.Application.Dtos.TableTemplates;
using Crm.Application.Interfaces;
using Crm.Domain.Common;
using Crm.Domain.Constants;
using Crm.Domain.Entities;
using Crm.Domain.Enums;
using Crm.Domain.Exceptions;
using Crm.Domain.Extensions;
using Crm.Domain.Interfaces.Repositories;
using Crm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Crm.Api.DemoMode.DemoData;

/// <summary>
/// Fills an empty, already migrated database with fictional demo content: the organisation, roles,
/// the public demo accounts, a handful of colleagues and custom tables with records.
/// </summary>
/// <remarks>
/// <para>
/// The seeder is meant to run once at application startup, after the migrations and the regular database seeders
/// (the admin role and the system table templates must already exist). It needs no HTTP context and no current user.
/// </para>
/// <para>
/// It is idempotent: when the database already contains at least one user nothing is changed.
/// All writes happen in a single transaction, so a failed run leaves the database untouched.
/// </para>
/// <para>
/// Mediator commands are deliberately not used: each of them opens and commits its own transaction and the first
/// user/role flows expect an HTTP caller. The seeder calls the same building blocks the command handlers use instead
/// (<see cref="IIdentityService"/>, <see cref="IRoleIdentityService"/>, the repositories and the domain validation
/// helpers), so password policy, unique e-mails, field schema rules and record payload validation stay enforced.
/// </para>
/// </remarks>
public sealed partial class DemoDataSeeder(
    ApplicationDbContext dbContext,
    IUserRepository userRepository,
    INgoRepository ngoRepository,
    IAuthRoleRepository roleRepository,
    IRoleIdentityService roleIdentityService,
    IIdentityService identityService,
    IUserCustomFieldRepository userCustomFieldRepository,
    ITableTemplateRepository tableTemplateRepository,
    ICustomTableRepository customTableRepository,
    ICustomRecordRepository customRecordRepository,
    IProjectRepository projectRepository,
    ITopicRepository topicRepository,
    ITagRepository tagRepository,
    IProjectTaskRepository taskRepository,
    ITaskCommentRepository commentRepository,
    TimeProvider timeProvider,
    ILogger<DemoDataSeeder> logger)
{
    // Long enough to satisfy any configurable RequiredLength (the options allow up to 100 characters).
    private const int UnusablePasswordHexLength = 128;

    // Comments written on the same day are this far apart, so they keep their order.
    private const int CommentSpacingMinutes = 37;

    /// <summary>
    /// Seeds the demo content unless the database already contains users.
    /// </summary>
    /// <param name="accounts">The public demo accounts to create. Each one becomes an active user with the given role.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A task that represents the asynchronous seeding operation.</returns>
    /// <exception cref="ArgumentException">Thrown when no accounts are given, an account is invalid or an e-mail is repeated.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the regular seeders have not created the admin role or the system table template.</exception>
    public async Task SeedAsync(IReadOnlyList<DemoAccountOptions> accounts, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(accounts);
        EnsureValidAccounts(accounts);

        if (await userRepository.AnyAsync(cancellationToken))
        {
            LogDemoDataAlreadySeeded(logger);
            return;
        }

        LogSeedingDemoData(logger, accounts.Count);

        var strategy = dbContext.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(ct => SeedInTransactionAsync(accounts, ct), cancellationToken);

        LogDemoDataSeeded(logger);
    }

    private static void EnsureValidAccounts(IReadOnlyList<DemoAccountOptions> accounts)
    {
        if (accounts.Count == 0)
        {
            throw new ArgumentException("At least one demo account is required.", nameof(accounts));
        }

        var emails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < accounts.Count; i++)
        {
            var account = accounts[i]
                ?? throw new ArgumentException($"Demo account #{i + 1} is null.", nameof(accounts));

            var errors = new List<ValidationResult>();
            if (!Validator.TryValidateObject(account, new ValidationContext(account), errors, validateAllProperties: true))
            {
                string details = string.Join(" ", errors.Select(e => e.ErrorMessage));
                throw new ArgumentException($"Demo account #{i + 1} is invalid. {details}", nameof(accounts));
            }

            if (!emails.Add(account.Email))
            {
                throw new ArgumentException($"Demo account #{i + 1} repeats the e-mail of another demo account.", nameof(accounts));
            }
        }
    }

    // The fictional colleagues are never meant to be signed in to, so nobody learns their passwords.
    private static string CreateUnusablePassword() =>
        $"{RandomNumberGenerator.GetHexString(UnusablePasswordHexLength, lowercase: true)}-Aa1!";

    private async Task SeedInTransactionAsync(IReadOnlyList<DemoAccountOptions> accounts, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var now = timeProvider.GetUtcNow();

            var ngoId = await EnsureNgoAsync(now, cancellationToken);
            await EnsureRolesAsync(accounts, cancellationToken);
            var userFields = await EnsureUserCustomFieldsAsync(cancellationToken);
            var people = await CreateUsersAsync(accounts, ngoId, now, userFields, cancellationToken);
            await CreateDonorTableAsync(ngoId, now, cancellationToken);
            await CreateVolunteerTableAsync(ngoId, now, cancellationToken);
            await CreateTopicTablesAsync(ngoId, now, cancellationToken);
            await CreateProjectsAsync(people, now, cancellationToken);

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            // The transaction is rolled back on dispose; drop the half-built entities so they cannot be saved later.
            dbContext.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task<Guid> EnsureNgoAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (await ngoRepository.AnyAsync(cancellationToken))
        {
            return await ngoRepository.GetIdAsync(cancellationToken);
        }

        var ngo = await ngoRepository.CreateAsync(
            new Ngo
            {
                Name = DemoDataContent.NgoName,
                CreatedAt = now.UtcDateTime.AddDays(-DemoDataContent.NgoAgeDays),
            },
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        LogDemoNgoCreated(logger, ngo.Id);

        return ngo.Id;
    }

    private async Task EnsureRolesAsync(IReadOnlyList<DemoAccountOptions> accounts, CancellationToken cancellationToken)
    {
        foreach (string roleName in accounts.Select(a => a.Role).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await RoleExistsAsync(roleName, cancellationToken))
            {
                LogDemoRoleAlreadyExists(logger, roleName);
                continue;
            }

            if (string.Equals(roleName, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Role '{RoleConstants.Admin}' does not exist. Run the regular database seeders before seeding demo data.");
            }

            var blueprint = DemoDataContent.GetRoleBlueprint(roleName);

            var roleId = await roleIdentityService.CreateRoleAsync(
                roleName,
                blueprint.FeminitiveName,
                blueprint.PluralName,
                cancellationToken);

            foreach (var right in blueprint.Rights)
            {
                await roleIdentityService.AddPermissionToRoleAsync(roleId, right.ToClaimValue(), cancellationToken);
            }

            LogDemoRoleCreated(logger, roleName, roleId, blueprint.Rights.Count);
        }
    }

    private async Task<bool> RoleExistsAsync(string roleName, CancellationToken cancellationToken)
    {
        try
        {
            await roleRepository.EnsureExistsAsync(roleName, cancellationToken);
            return true;
        }
        catch (NotFoundException)
        {
            return false;
        }
    }

    /// <summary>
    /// Creates the shared schema of user custom fields, unless the database already has one: then the demo profiles
    /// fill in only those of its fields that have the demo names.
    /// </summary>
    private async Task<IReadOnlyList<UserCustomField>> EnsureUserCustomFieldsAsync(CancellationToken cancellationToken)
    {
        var existing = await userCustomFieldRepository.GetAllOrderedAsync(cancellationToken);

        if (existing.Count > 0)
        {
            LogDemoUserCustomFieldsAlreadyExist(logger, existing.Count);
            return existing;
        }

        var fields = DemoDataContent.CreateUserCustomFields();
        fields.EnsureValidFieldSchema();

        await userCustomFieldRepository.ApplySchemaChangesAsync(addedFields: fields, removedFields: [], cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        LogDemoUserCustomFieldsCreated(logger, fields.Count);

        return fields;
    }

    // Returns the ids of the created fictional people by the e-mail local part of their profile (see DemoProjects).
    private async Task<Dictionary<string, Guid>> CreateUsersAsync(
        IReadOnlyList<DemoAccountOptions> accounts,
        Guid ngoId,
        DateTimeOffset now,
        IReadOnlyList<UserCustomField> userFields,
        CancellationToken cancellationToken)
    {
        var people = new Dictionary<string, Guid>(StringComparer.Ordinal);

        for (int i = 0; i < accounts.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var account = accounts[i];
            var profile = DemoDataContent.CreateAccountProfile(i, account.Name, ngoId, now, userFields);

            var user = await identityService.CreateUserAsync(account.Email, account.Password, profile, cancellationToken);
            await identityService.AddToRoleAsync(user.Id, account.Role, cancellationToken);

            if (i < DemoDataContent.AccountProfiles.Count)
            {
                people[DemoDataContent.AccountProfiles[i].EmailLocalPart] = user.Id;
            }
        }

        var accountEmails = accounts.Select(a => a.Email).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var colleagueRoles = accounts
            .Select(a => a.Role)
            .Where(role => !string.Equals(role, RoleConstants.Admin, StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        int colleagueCount = 0;

        for (int i = 0; i < DemoDataContent.Colleagues.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var colleague = DemoDataContent.Colleagues[i];
            string email = DemoDataContent.Email(colleague.EmailLocalPart);

            if (accountEmails.Contains(email))
            {
                continue;
            }

            var profile = DemoDataContent.CreateProfile(colleague, ngoId, now, userFields);
            var user = await identityService.CreateUserAsync(email, CreateUnusablePassword(), profile, cancellationToken);
            people[colleague.EmailLocalPart] = user.Id;

            if (colleagueRoles.Count > 0)
            {
                await identityService.AddToRoleAsync(user.Id, colleagueRoles[i % colleagueRoles.Count], cancellationToken);
            }

            colleagueCount++;
        }

        LogDemoUsersCreated(logger, accounts.Count, colleagueCount);

        return people;
    }

    private async Task CreateDonorTableAsync(Guid ngoId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var systemPresets = await tableTemplateRepository.GetPagedAsync<TableTemplateDto>(
            onlySystemPresets: true,
            pageSize: PaginationConstants.MaxPageSize,
            cancellationToken: cancellationToken);

        var template = systemPresets.Items.FirstOrDefault(
            t => string.Equals(t.Name, DemoDataContent.DonorTemplateName, StringComparison.Ordinal))
            ?? throw new InvalidOperationException(
                $"System table template '{DemoDataContent.DonorTemplateName}' does not exist. Run the regular database seeders before seeding demo data.");

        // Same instantiation as CreateCustomTableFromTemplateCommandHandler: the template's name, description and fields.
        var table = new CustomTable
        {
            NgoId = ngoId,
            Name = template.Name,
            Description = template.Description,
            SourceTemplateId = template.Id,
            Fields =
            [
                .. template.Fields.Select(f => new CustomField
                {
                    Name = f.Name,
                    IsRequired = f.IsRequired,
                    Order = f.Order,
                }),
            ],
        };

        await CreateTableWithRecordsAsync(table, DemoDataContent.CreateDonorRows(), now, cancellationToken);
    }

    private Task CreateVolunteerTableAsync(Guid ngoId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var table = new CustomTable
        {
            Name = DemoDataContent.VolunteerTableName,
            Description = DemoDataContent.VolunteerTableDescription,
            NgoId = ngoId,
            Fields = DemoDataContent.CreateVolunteerFields(),
        };

        return CreateTableWithRecordsAsync(table, DemoDataContent.CreateVolunteerRows(now), now, cancellationToken);
    }

    private async Task CreateTopicTablesAsync(Guid ngoId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var definition in DemoTables.All)
        {
            var table = new CustomTable
            {
                Name = definition.Name,
                Description = definition.Description,
                NgoId = ngoId,
                Fields = definition.CreateFields(),
            };

            await CreateTableWithRecordsAsync(table, definition.CreateRows(now), now, cancellationToken);
        }
    }

    // The same building blocks as the project, topic, tag, task and comment command handlers. A project whose
    // manager is not among the created people (other demo accounts are configured) is left out; so are members
    // and assignees who are missing.
    private async Task CreateProjectsAsync(
        Dictionary<string, Guid> people,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        foreach (var definition in DemoProjects.All)
        {
            cancellationToken.ThrowIfCancellationRequested();

            List<DemoProjects.MemberDefinition> members = [.. definition.Members.Where(m => people.ContainsKey(m.Person))];
            var manager = members.FirstOrDefault(m => m.Claim == ProjectClaim.Manage);

            if (manager is null)
            {
                continue;
            }

            var managerId = people[manager.Person];
            var createdAt = DemoProjects.At(now, definition.StartDay - DemoProjects.ProjectLeadDays);

            var project = new Project
            {
                Title = definition.Title,
                Description = definition.Description,
                Visibility = definition.Visibility,
                StartDate = DemoProjects.At(now, definition.StartDay),
                EndDate = definition.EndDay is { } endDay ? DemoProjects.At(now, endDay) : null,
                CreatedAt = createdAt,
                UpdatedAt = createdAt,
                CreatedBy = managerId,
                UpdatedBy = managerId,
                Members =
                [
                    .. members.Select(m => new ProjectMember
                    {
                        UserId = people[m.Person],
                        Claim = m.Claim,
                        RoleTitle = m.RoleTitle,
                        JoinedAt = createdAt,
                    }),
                ],
            };

            project.EnsureValidDateRange();
            await projectRepository.CreateAsync(project, cancellationToken);

            var topicIds = new Dictionary<string, Guid>(StringComparer.Ordinal);

            for (int i = 0; i < definition.Topics.Count; i++)
            {
                var topic = new Topic { ProjectId = project.Id, Order = (byte)i, CreatedAt = createdAt, UpdatedAt = createdAt }
                    .SetTitle(definition.Topics[i]);

                await topicRepository.CreateAsync(topic, cancellationToken);
                topicIds[definition.Topics[i]] = topic.Id;
            }

            var tagIds = new Dictionary<string, Guid>(StringComparer.Ordinal);

            foreach (string tagTitle in definition.Tags)
            {
                var tag = new Tag { ProjectId = project.Id, CreatedAt = createdAt, UpdatedAt = createdAt }.SetTitle(tagTitle);

                await tagRepository.CreateAsync(tag, cancellationToken);
                tagIds[tagTitle] = tag.Id;
            }

            var memberIds = members.Select(m => people[m.Person]).ToHashSet();
            var comments = new List<(TaskComment Comment, Guid AuthorId)>();

            foreach (var taskDefinition in definition.Tasks)
            {
                var taskCreatedAt = DemoProjects.At(now, DemoProjects.CreatedDay(taskDefinition));
                var authorId = people.TryGetValue(taskDefinition.Author, out Guid author) ? author : managerId;

                var task = new ProjectTask
                {
                    ProjectId = project.Id,
                    TopicId = topicIds[taskDefinition.Topic],
                    Title = taskDefinition.Title,
                    Description = taskDefinition.Description,
                    Priority = taskDefinition.Priority,
                    StartDate = DemoProjects.At(now, taskDefinition.StartDay),
                    CreatedAt = taskCreatedAt,
                    CreatedBy = authorId,
                    UpdatedBy = authorId,
                };

                task.ApplyFullStatusUpdate(
                    taskDefinition.Status,
                    taskDefinition.EndDay is { } taskEndDay ? DemoProjects.At(now, taskEndDay) : null,
                    now.UtcDateTime);

                // The last change: the day a finished task was finished, otherwise the day it was created.
                bool finished = taskDefinition.Status is ProjectTaskStatus.Done or ProjectTaskStatus.Completed;
                task.UpdatedAt = finished && task.EndDate is { } finishedAt && finishedAt <= now.UtcDateTime
                    ? finishedAt
                    : taskCreatedAt;

                await taskRepository.CreateAsync(task, cancellationToken);

                List<Guid> assigneeIds =
                [
                    .. taskDefinition.Assignees
                        .Where(people.ContainsKey)
                        .Select(person => people[person])
                        .Where(memberIds.Contains),
                ];

                await taskRepository.AssignToTaskAsync(task.Id, assigneeIds, cancellationToken);
                await tagRepository.AddToTaskAsync(task.Id, [.. (taskDefinition.Tags ?? []).Select(t => tagIds[t])], cancellationToken);

                var commentDefinitions = taskDefinition.Comments ?? [];

                for (int i = 0; i < commentDefinitions.Count; i++)
                {
                    var commentDefinition = commentDefinitions[i];

                    if (!people.TryGetValue(commentDefinition.Author, out Guid commentAuthorId))
                    {
                        continue;
                    }

                    var writtenAt = DemoProjects.At(now, commentDefinition.Day).AddMinutes(i * CommentSpacingMinutes);

                    comments.Add((
                        new TaskComment
                        {
                            TaskId = task.Id,
                            UserId = commentAuthorId,
                            Content = commentDefinition.Content,
                            CreatedAt = writtenAt,
                            UpdatedAt = writtenAt,
                        },
                        commentAuthorId));
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            // Oldest first, each saved before the next: a comment is unread for everyone else, as when written in the API.
            foreach (var (comment, commentAuthorId) in comments.OrderBy(c => c.Comment.CreatedAt))
            {
                await commentRepository.CreateAsync(comment, cancellationToken);
                await dbContext.SaveChangesAsync(cancellationToken);
                await commentRepository.MarkUnreadForOtherUsersAsync(comment, commentAuthorId, cancellationToken);
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            LogDemoProjectCreated(logger, project.Title, project.Id, topicIds.Count, definition.Tasks.Count, comments.Count);
        }
    }

    private async Task CreateTableWithRecordsAsync(
        CustomTable table,
        List<Dictionary<string, string?>> rows,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        table.Fields.EnsureValidFieldSchema();

        await customTableRepository.CreateAsync(table, cancellationToken);

        List<CustomField> fields = [.. table.Fields.OrderBy(f => f.Order)];

        // Rows keep the authored order: in the manual order (evenly spaced positions, as after a rebalance)
        // and when sorted by Id (explicit, increasing UUIDv7 values).
        var positions = FractionalIndex.GenerateEvenlySpaced(rows.Count);
        var firstRecordTime = now.AddMinutes(-rows.Count);

        var records = rows
            .Select((row, index) => new CustomRecord
            {
                Id = Guid.CreateVersion7(firstRecordTime.AddMinutes(index)),
                CustomTableId = table.Id,
                Position = positions[index],
                Data = DemoDataContent.ToFieldValues(fields, row).ValidateAndBackfillPayload(fields),
            })
            .ToList();

        await customRecordRepository.CreateAsync(records, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        LogDemoTableCreated(logger, table.Name, table.Id, fields.Count, records.Count);
    }

    [LoggerMessage(EventId = LogEventIds.DemoDataAlreadySeeded, Level = LogLevel.Information, Message = "Demo data seeding skipped: the database already contains users.")]
    private static partial void LogDemoDataAlreadySeeded(ILogger logger);

    [LoggerMessage(EventId = LogEventIds.SeedingDemoData, Level = LogLevel.Information, Message = "Seeding demo data with {AccountCount} demo account(s).")]
    private static partial void LogSeedingDemoData(ILogger logger, int accountCount);

    [LoggerMessage(EventId = LogEventIds.DemoNgoCreated, Level = LogLevel.Information, Message = "Demo organisation created with ID: {NgoId}")]
    private static partial void LogDemoNgoCreated(ILogger logger, Guid ngoId);

    [LoggerMessage(EventId = LogEventIds.DemoRoleAlreadyExists, Level = LogLevel.Information, Message = "Demo role '{RoleName}' already exists and is left unchanged.")]
    private static partial void LogDemoRoleAlreadyExists(ILogger logger, string roleName);

    [LoggerMessage(EventId = LogEventIds.DemoRoleCreated, Level = LogLevel.Information, Message = "Demo role '{RoleName}' created with ID: {RoleId} and {PermissionCount} permission(s).")]
    private static partial void LogDemoRoleCreated(ILogger logger, string roleName, Guid roleId, int permissionCount);

    [LoggerMessage(EventId = LogEventIds.DemoUsersCreated, Level = LogLevel.Information, Message = "Created {AccountCount} demo account user(s) and {ColleagueCount} fictional colleague(s).")]
    private static partial void LogDemoUsersCreated(ILogger logger, int accountCount, int colleagueCount);

    [LoggerMessage(EventId = LogEventIds.DemoTableCreated, Level = LogLevel.Information, Message = "Demo table '{TableName}' created with ID: {TableId} containing {FieldCount} field(s) and {RecordCount} record(s).")]
    private static partial void LogDemoTableCreated(ILogger logger, string tableName, Guid tableId, int fieldCount, int recordCount);

    [LoggerMessage(EventId = LogEventIds.DemoDataSeeded, Level = LogLevel.Information, Message = "Demo data seeded successfully.")]
    private static partial void LogDemoDataSeeded(ILogger logger);

    [LoggerMessage(EventId = LogEventIds.DemoUserCustomFieldsAlreadyExist, Level = LogLevel.Information, Message = "The user custom fields schema already has {FieldCount} field(s) and is left unchanged.")]
    private static partial void LogDemoUserCustomFieldsAlreadyExist(ILogger logger, int fieldCount);

    [LoggerMessage(EventId = LogEventIds.DemoUserCustomFieldsCreated, Level = LogLevel.Information, Message = "Demo user custom fields schema created with {FieldCount} field(s).")]
    private static partial void LogDemoUserCustomFieldsCreated(ILogger logger, int fieldCount);

    [LoggerMessage(EventId = LogEventIds.DemoProjectCreated, Level = LogLevel.Information, Message = "Demo project '{ProjectTitle}' created with ID: {ProjectId} containing {TopicCount} topic(s), {TaskCount} task(s) and {CommentCount} comment(s).")]
    private static partial void LogDemoProjectCreated(ILogger logger, string projectTitle, Guid projectId, int topicCount, int taskCount, int commentCount);
}
