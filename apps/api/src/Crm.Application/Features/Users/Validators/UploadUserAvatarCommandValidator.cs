using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Commands;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for the <see cref="UploadUserAvatarCommand"/>.
/// </summary>
public sealed class UploadUserAvatarCommandValidator : AbstractValidator<UploadUserAvatarCommand>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UploadUserAvatarCommandValidator"/> class.
    /// </summary>
    public UploadUserAvatarCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationUserIdRequired);

        RuleFor(x => x.OriginalFileName)
            .ApplyImageFileNameRules();

        RuleFor(x => x.ContentStream)
            .ApplyNonEmptyStreamRules();
    }
}
