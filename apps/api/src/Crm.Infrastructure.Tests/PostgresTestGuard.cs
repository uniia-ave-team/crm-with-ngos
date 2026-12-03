namespace Crm.Infrastructure.Tests;

/// <summary>
/// Enforces loud failure when Docker is unavailable for PostgreSQL integration tests
/// unless explicitly opted into skipping via <c>ALLOW_SKIP_DOCKER_TESTS=true</c>.
/// </summary>
internal static class PostgresTestGuard
{
    private const string AllowSkipEnvVar = "ALLOW_SKIP_DOCKER_TESTS";

    /// <summary>
    /// Returns <see langword="true"/> when Docker is available; otherwise either skips (if opted in via environment variable)
    /// or fails the test loudly so CI/local runs never silently skip PostgreSQL integration coverage.
    /// </summary>
    /// <param name="isDockerAvailable">Whether Testcontainers started PostgreSQL successfully.</param>
    /// <param name="unavailableReason">The captured startup exception message, if any.</param>
    /// <returns><see langword="true"/> when the test should proceed; <see langword="false"/> if skipped.</returns>
    public static bool EnsureDockerOrSkip(bool isDockerAvailable, string? unavailableReason)
    {
        if (isDockerAvailable)
        {
            return true;
        }

        string? allowSkip = Environment.GetEnvironmentVariable(AllowSkipEnvVar);
        if (string.Equals(allowSkip, "true", StringComparison.OrdinalIgnoreCase) || allowSkip == "1")
        {
            Assert.Skip($"Docker is unavailable ({unavailableReason ?? "unknown reason"}) and {AllowSkipEnvVar} is enabled.");
            return false;
        }

        Assert.Fail(
            $"Docker is required to run PostgreSQL integration tests ({unavailableReason ?? "unknown reason"}). " +
            $"Start Docker or set {AllowSkipEnvVar}=true to skip explicitly.");
        return false;
    }
}
