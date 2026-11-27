using Crm.Application.Common.Validators;
using Crm.Application.Features.Roles.Queries;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Roles.Validators;

/// <summary>
/// Provides validation rules for the <see cref="GetRoleByIdQuery"/>.
/// </summary>
public sealed class GetRoleByIdQueryValidator : AbstractValidator<GetRoleByIdQuery>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GetRoleByIdQueryValidator"/> class.
    /// </summary>
    public GetRoleByIdQueryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationRoleIdRequired);
    }
}
