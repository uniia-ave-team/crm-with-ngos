using System.Globalization;
using Crm.Domain.Entities;
using Crm.Domain.Exceptions;
using Crm.Domain.Resources;
using Shouldly;

namespace Crm.Domain.Tests.Resources;

/// <summary>
/// Verifies culture-aware and default neutral formatting behavior of <see cref="ErrorMessageResolver"/>,
/// automatic discovery of satellite resource cultures, and <see cref="ILocalizableError"/> metadata on domain exceptions.
/// </summary>
public sealed class ErrorMessageResolverTests
{
    [Fact]
    public void FormatDefaultShouldResolveResourceCodeAndFormatArguments()
    {
        string message = ErrorMessageResolver.FormatDefault(ErrorCodes.EntityNotFoundByKey, nameof(Project), 42);

        message.ShouldBe("Entity 'Project' with key '42' was not found.");
    }

    [Fact]
    public void FormatShouldRecursivelyResolveNestedLocalizedMessageAndList()
    {
        var list = new LocalizedMessageList(
            [
                LocalizedMessage.Create(ErrorCodes.IdentityPasswordTooShort, 8),
                new LocalizedMessage(ErrorCodes.IdentityPasswordRequiresDigit),
            ]);

        var composite = LocalizedMessage.Create(ErrorCodes.UserOperationFailed, "Create", list);

        string formatted = ErrorMessageResolver.Format(composite, CultureInfo.InvariantCulture);

        formatted.ShouldBe("User operation 'Create' failed: Passwords must be at least 8 characters. | Passwords must have at least one digit ('0'-'9').");
    }

    [Fact]
    public void FormatShouldFallBackToDefaultResourceTableForUnavailableCulture()
    {
        var french = CultureInfo.GetCultureInfo("fr-FR");

        string formatted = ErrorMessageResolver.Format(
            ErrorCodes.TaskAttachmentLimitExceeded,
            [10],
            french);

        formatted.ShouldBe("Task cannot have more than 10 attachments.");
    }

    [Theory]
    [InlineData("en", "Entity 'Project' with key '42' was not found.")]
    [InlineData("uk", "Сутність 'Project' із ключем '42' не знайдено.")]
    [InlineData("uk-UA", "Сутність 'Project' із ключем '42' не знайдено.")]
    [InlineData("be", "Сутнасць 'Project' з ключом '42' не знойдзена.")]
    [InlineData("be-BY", "Сутнасць 'Project' з ключом '42' не знойдзена.")]
    [InlineData("crh", "'42' anahtarlı 'Project' obyektı tapılmadı.")]
    public void FormatShouldResolveTranslatedMessageForAllSupportedCultures(string cultureName, string expected)
    {
        var culture = CultureInfo.GetCultureInfo(cultureName);

        string formatted = ErrorMessageResolver.Format(
            ErrorCodes.EntityNotFoundByKey,
            [nameof(Project), 42],
            culture);

        formatted.ShouldBe(expected);
        ErrorMessageResolver.FormatDefault(ErrorCodes.EntityNotFoundByKey, nameof(Project), 42)
            .ShouldBe("Entity 'Project' with key '42' was not found.");
    }

    [Fact]
    public void FormatShouldPreserveLiteralFallbackWhenKeyNotInResourceFile()
    {
        string literal = "Custom literal fallback message.";

        string formatted = ErrorMessageResolver.Format(new LocalizedMessage(literal), CultureInfo.InvariantCulture);

        formatted.ShouldBe(literal);
    }

    [Fact]
    public void DiscoverAvailableCulturesShouldAutoDetectSatelliteAssembliesAndIgnoreInvalidFolders()
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), $"crm-cultures-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(Path.Combine(tempRoot, "uk"));
            Directory.CreateDirectory(Path.Combine(tempRoot, "pl"));
            Directory.CreateDirectory(Path.Combine(tempRoot, "crh"));
            Directory.CreateDirectory(Path.Combine(tempRoot, "de-DE"));
            Directory.CreateDirectory(Path.Combine(tempRoot, "fr"));
            Directory.CreateDirectory(Path.Combine(tempRoot, "runtimes"));

            File.WriteAllBytes(Path.Combine(tempRoot, "uk", "Crm.Domain.resources.dll"), []);
            File.WriteAllBytes(Path.Combine(tempRoot, "pl", "Crm.Domain.resources.dll"), []);
            File.WriteAllBytes(Path.Combine(tempRoot, "crh", "Crm.Domain.resources.dll"), []);
            File.WriteAllBytes(Path.Combine(tempRoot, "de-DE", "Crm.Domain.resources.dll"), []);
            File.WriteAllBytes(Path.Combine(tempRoot, "runtimes", "Crm.Domain.resources.dll"), []);

            CultureInfo defaultCulture = CultureInfo.GetCultureInfo("en");
            IReadOnlyList<CultureInfo> cultures = ErrorMessageResolver.DiscoverAvailableCultures(
                defaultCulture,
                [tempRoot],
                "Crm.Domain");

            cultures.Select(c => c.Name).ShouldBe(["en", "crh", "de-DE", "pl", "uk"]);
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }
    }

    [Fact]
    public void GetAvailableCulturesShouldIncludeDefaultFirstAndAllBuiltSatelliteCultures()
    {
        CultureInfo defaultCulture = ErrorMessageResolver.GetDefaultCulture();
        IReadOnlyList<CultureInfo> available = ErrorMessageResolver.GetAvailableCultures();

        available.ShouldNotBeEmpty();
        available[0].Name.ShouldBe(defaultCulture.Name);
        available.Select(c => c.Name).ShouldContain("be");
        available.Select(c => c.Name).ShouldContain("crh");
        available.Select(c => c.Name).ShouldContain("uk");
    }

    [Fact]
    public void LocalizableExceptionsShouldExposeResourceCodeAndDefaultMessage()
    {
        var projectId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var forbidden = new ForbiddenAccessException(ErrorCodes.ProjectPermissionDenied, userId, "Projects.Manage", projectId);
        forbidden.LocalizedMessage.Code.ShouldBe(ErrorCodes.ProjectPermissionDenied);
        forbidden.Message.ShouldBe($"User '{userId}' does not have 'Projects.Manage' permission on project '{projectId}'.");

        var authFailed = new AuthenticationFailedException(ErrorCodes.InvalidEmailOrPassword);
        authFailed.LocalizedMessage.Code.ShouldBe(ErrorCodes.InvalidEmailOrPassword);
        authFailed.Message.ShouldBe("Invalid email or password.");

        var nestedAssignment = new CannotAssignUserToTaskException(
            userId,
            LocalizedMessage.Create(ErrorCodes.NoPrivateProjectAccess, projectId));
        nestedAssignment.LocalizedMessage.Code.ShouldBe(ErrorCodes.CannotAssignUserToTask);
        nestedAssignment.Message.ShouldBe(
            $"User with ID '{userId}' cannot be assigned to the task: The user does not have access to private project '{projectId}'.");
    }
}
