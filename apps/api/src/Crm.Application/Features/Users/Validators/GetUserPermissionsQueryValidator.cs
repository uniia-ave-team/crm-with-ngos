using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Queries;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for the <see cref="GetUserPermissionsQuery"/>.
/// </summary>
public sealed class GetUserPermissionsQueryValidator : AbstractValidator<GetUserPermissionsQuery>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GetUserPermissionsQueryValidator"/> class.
    /// </summary>
    public GetUserPermissionsQueryValidator()
    {
        RuleFor(x => x.RoleIds)
            .NotNull().WithLocalizedMessage(ErrorCodes.ValidationRoleIdsCollectionNull);

        RuleForEach(x => x.RoleIds)
            .NotEmpty().WithLocalizedMessage(ErrorCodes.ValidationRoleIdRequired)
            .When(x => x.RoleIds is not null);
    }
}
