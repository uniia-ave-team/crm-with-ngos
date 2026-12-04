using Crm.Application.Common.Validators;
using Crm.Application.Features.LoginPageImages.Queries;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.LoginPageImages.Validators;

/// <summary>
/// Provides validation rules for the <see cref="GetLoginPageImageByIdQuery"/>.
/// </summary>
public sealed class GetLoginPageImageByIdQueryValidator : AbstractValidator<GetLoginPageImageByIdQuery>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GetLoginPageImageByIdQueryValidator"/> class.
    /// </summary>
    public GetLoginPageImageByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationLoginPageImageIdRequired);
    }
}
