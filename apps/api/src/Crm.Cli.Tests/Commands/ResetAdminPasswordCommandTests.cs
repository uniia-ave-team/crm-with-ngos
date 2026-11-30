using Crm.Application.Dtos.Users;
using Crm.Application.Interfaces;
using Crm.Cli.Commands;
using Crm.Cli.Models;
using Crm.Cli.Parsing;
using Crm.Domain.Constants;
using Crm.Domain.Interfaces.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;

namespace Crm.Cli.Tests.Commands;

/// <summary>
/// Unit tests for <see cref="ResetAdminPasswordCommand"/> with passwords piped through standard input.
/// </summary>
public class ResetAdminPasswordCommandTests
{
    private static readonly HashSet<string> BooleanFlags = new(StringComparer.OrdinalIgnoreCase)
    {
        "help",
        "h",
    };

    private static readonly UserBasicDto Admin = new(Guid.NewGuid(), "admin@example.org");

    [Fact]
    public async Task ExecuteShouldResetPasswordReadFromPipedInput()
    {
        var ct = TestContext.Current.CancellationToken;
        var identityService = CreateIdentityService();
        using var console = new FakeCliConsole("Changed-2b\nChanged-2b\n");

        int exitCode = await CreateCommand(identityService, console).ExecuteAsync(ParseArgs(), ct);

        exitCode.ShouldBe(0);
        await identityService.Received(1).ResetPasswordAsync(Admin.Id, "Changed-2b", ct);
    }

    [Fact]
    public async Task ExecuteShouldNotResetPasswordWhenPipedPasswordsDiffer()
    {
        var ct = TestContext.Current.CancellationToken;
        var identityService = CreateIdentityService();
        using var console = new FakeCliConsole("Changed-2b\nChanged-3c\n");

        int exitCode = await CreateCommand(identityService, console).ExecuteAsync(ParseArgs(), ct);

        exitCode.ShouldBe(1);
        await identityService.DidNotReceive().ResetPasswordAsync(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    private static IIdentityService CreateIdentityService()
    {
        var identityService = Substitute.For<IIdentityService>();
        identityService.IsInRoleAsync(Admin.Id, RoleConstants.Admin, Arg.Any<CancellationToken>()).Returns(true);
        return identityService;
    }

    private static ResetAdminPasswordCommand CreateCommand(IIdentityService identityService, FakeCliConsole console)
    {
        var authUserRepository = Substitute.For<IAuthUserRepository>();
        authUserRepository.GetAsync<UserBasicDto>(Admin.Email, Arg.Any<CancellationToken>()).Returns(Admin);

        return new ResetAdminPasswordCommand(
            identityService,
            authUserRepository,
            console,
            NullLogger<ResetAdminPasswordCommand>.Instance);
    }

    private static CliArguments ParseArgs()
        => CommandLineParser.Parse(["reset-password", "--email", Admin.Email], BooleanFlags);
}
