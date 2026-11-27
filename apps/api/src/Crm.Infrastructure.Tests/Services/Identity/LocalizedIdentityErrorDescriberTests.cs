using Crm.Application.Enums;
using Crm.Application.Exceptions;
using Crm.Domain.Resources;
using Crm.Infrastructure.Extensions;
using Crm.Infrastructure.Services.Identity;
using Microsoft.AspNetCore.Identity;
using Shouldly;

namespace Crm.Infrastructure.Tests.Services.Identity;

/// <summary>
/// Verifies that <see cref="LocalizedIdentityErrorDescriber"/> maps all standard ASP.NET Core Identity errors
/// to <see cref="LocalizedIdentityError"/> instances backed by <see cref="ErrorCodes"/> keys
/// and integrates cleanly with <see cref="IdentityResultExtensions.ToLocalizedErrors"/> and <see cref="UserOperationException"/>.
/// </summary>
public sealed class LocalizedIdentityErrorDescriberTests
{
    private readonly LocalizedIdentityErrorDescriber _describer = new();

    [Fact]
    public void AllOverriddenIdentityErrorsShouldReturnLocalizedIdentityErrorWithExpectedErrorCode()
    {
        (IdentityError Error, string ExpectedCode)[] cases =
        [
            (_describer.DefaultError(), ErrorCodes.IdentityDefaultError),
            (_describer.ConcurrencyFailure(), ErrorCodes.IdentityConcurrencyFailure),
            (_describer.PasswordMismatch(), ErrorCodes.IdentityPasswordMismatch),
            (_describer.InvalidToken(), ErrorCodes.IdentityInvalidToken),
            (_describer.LoginAlreadyAssociated(), ErrorCodes.IdentityLoginAlreadyAssociated),
            (_describer.InvalidUserName("bad!"), ErrorCodes.IdentityInvalidUserName),
            (_describer.InvalidEmail("bad-email"), ErrorCodes.IdentityInvalidEmail),
            (_describer.DuplicateUserName("alice"), ErrorCodes.IdentityDuplicateUserName),
            (_describer.DuplicateEmail("alice@example.org"), ErrorCodes.IdentityDuplicateEmail),
            (_describer.InvalidRoleName("bad!"), ErrorCodes.IdentityInvalidRoleName),
            (_describer.DuplicateRoleName("Admin"), ErrorCodes.IdentityDuplicateRoleName),
            (_describer.UserAlreadyHasPassword(), ErrorCodes.IdentityUserAlreadyHasPassword),
            (_describer.UserLockoutNotEnabled(), ErrorCodes.IdentityUserLockoutNotEnabled),
            (_describer.UserAlreadyInRole("Admin"), ErrorCodes.IdentityUserAlreadyInRole),
            (_describer.UserNotInRole("Admin"), ErrorCodes.IdentityUserNotInRole),
            (_describer.PasswordTooShort(8), ErrorCodes.IdentityPasswordTooShort),
            (_describer.PasswordRequiresNonAlphanumeric(), ErrorCodes.IdentityPasswordRequiresNonAlphanumeric),
            (_describer.PasswordRequiresDigit(), ErrorCodes.IdentityPasswordRequiresDigit),
            (_describer.PasswordRequiresLower(), ErrorCodes.IdentityPasswordRequiresLower),
            (_describer.PasswordRequiresUpper(), ErrorCodes.IdentityPasswordRequiresUpper),
            (_describer.PasswordRequiresUniqueChars(4), ErrorCodes.IdentityPasswordRequiresUniqueChars),
        ];

        foreach ((IdentityError error, string expectedCode) in cases)
        {
            var localizedError = error.ShouldBeOfType<LocalizedIdentityError>();
            localizedError.LocalizedMessage.Code.ShouldBe(expectedCode);
            localizedError.Description.ShouldNotBeNullOrWhiteSpace();
            localizedError.Description.ShouldNotBe(expectedCode);
        }
    }

    [Fact]
    public void ToLocalizedErrorsShouldPreserveResourceCodesIntoUserOperationException()
    {
        var result = IdentityResult.Failed(
            _describer.DuplicateEmail("user@example.org"),
            _describer.PasswordTooShort(8));

        var exception = new UserOperationException(UserOperation.Create, result.ToLocalizedErrors());

        exception.LocalizedMessage.Code.ShouldBe(ErrorCodes.UserOperationFailed);
        exception.Message.ShouldBe(
            "User operation 'Create' failed: Email 'user@example.org' is already taken. | Passwords must be at least 8 characters.");
    }
}
