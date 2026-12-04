using Crm.Domain.Resources;
using Microsoft.AspNetCore.Identity;

namespace Crm.Infrastructure.Services.Identity;

/// <summary>
/// Custom <see cref="IdentityErrorDescriber"/> that maps ASP.NET Core Identity error codes
/// to sequential resource keys in <c>Messages.resx</c> via <see cref="LocalizedIdentityError"/>.
/// </summary>
public sealed class LocalizedIdentityErrorDescriber : IdentityErrorDescriber
{
    /// <inheritdoc />
    public override IdentityError DefaultError() =>
        Create(nameof(DefaultError), ErrorCodes.IdentityDefaultError);

    /// <inheritdoc />
    public override IdentityError ConcurrencyFailure() =>
        Create(nameof(ConcurrencyFailure), ErrorCodes.IdentityConcurrencyFailure);

    /// <inheritdoc />
    public override IdentityError PasswordMismatch() =>
        Create(nameof(PasswordMismatch), ErrorCodes.IdentityPasswordMismatch);

    /// <inheritdoc />
    public override IdentityError InvalidToken() =>
        Create(nameof(InvalidToken), ErrorCodes.IdentityInvalidToken);

    /// <inheritdoc />
    public override IdentityError LoginAlreadyAssociated() =>
        Create(nameof(LoginAlreadyAssociated), ErrorCodes.IdentityLoginAlreadyAssociated);

    /// <inheritdoc />
    public override IdentityError InvalidUserName(string? userName) =>
        Create(nameof(InvalidUserName), ErrorCodes.IdentityInvalidUserName, userName);

    /// <inheritdoc />
    public override IdentityError InvalidEmail(string? email) =>
        Create(nameof(InvalidEmail), ErrorCodes.IdentityInvalidEmail, email);

    /// <inheritdoc />
    public override IdentityError DuplicateUserName(string userName) =>
        Create(nameof(DuplicateUserName), ErrorCodes.IdentityDuplicateUserName, userName);

    /// <inheritdoc />
    public override IdentityError DuplicateEmail(string email) =>
        Create(nameof(DuplicateEmail), ErrorCodes.IdentityDuplicateEmail, email);

    /// <inheritdoc />
    public override IdentityError InvalidRoleName(string? role) =>
        Create(nameof(InvalidRoleName), ErrorCodes.IdentityInvalidRoleName, role);

    /// <inheritdoc />
    public override IdentityError DuplicateRoleName(string role) =>
        Create(nameof(DuplicateRoleName), ErrorCodes.IdentityDuplicateRoleName, role);

    /// <inheritdoc />
    public override IdentityError UserAlreadyHasPassword() =>
        Create(nameof(UserAlreadyHasPassword), ErrorCodes.IdentityUserAlreadyHasPassword);

    /// <inheritdoc />
    public override IdentityError UserLockoutNotEnabled() =>
        Create(nameof(UserLockoutNotEnabled), ErrorCodes.IdentityUserLockoutNotEnabled);

    /// <inheritdoc />
    public override IdentityError UserAlreadyInRole(string role) =>
        Create(nameof(UserAlreadyInRole), ErrorCodes.IdentityUserAlreadyInRole, role);

    /// <inheritdoc />
    public override IdentityError UserNotInRole(string role) =>
        Create(nameof(UserNotInRole), ErrorCodes.IdentityUserNotInRole, role);

    /// <inheritdoc />
    public override IdentityError PasswordTooShort(int length) =>
        Create(nameof(PasswordTooShort), ErrorCodes.IdentityPasswordTooShort, length);

    /// <inheritdoc />
    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Create(nameof(PasswordRequiresNonAlphanumeric), ErrorCodes.IdentityPasswordRequiresNonAlphanumeric);

    /// <inheritdoc />
    public override IdentityError PasswordRequiresDigit() =>
        Create(nameof(PasswordRequiresDigit), ErrorCodes.IdentityPasswordRequiresDigit);

    /// <inheritdoc />
    public override IdentityError PasswordRequiresLower() =>
        Create(nameof(PasswordRequiresLower), ErrorCodes.IdentityPasswordRequiresLower);

    /// <inheritdoc />
    public override IdentityError PasswordRequiresUpper() =>
        Create(nameof(PasswordRequiresUpper), ErrorCodes.IdentityPasswordRequiresUpper);

    /// <inheritdoc />
    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Create(nameof(PasswordRequiresUniqueChars), ErrorCodes.IdentityPasswordRequiresUniqueChars, uniqueChars);

    private static LocalizedIdentityError Create(string identityCode, string errorCode, params object?[] args) =>
        new(identityCode, LocalizedMessage.Create(errorCode, args));
}
