using Crm.Application.Common.Validators;
using Crm.Application.Features.Users.Queries;
using Crm.Domain.Extensions;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Features.Users.Validators;

/// <summary>
/// Provides validation rules for the <see cref="GetUsersQuery"/>.
/// </summary>
public sealed class GetUsersQueryValidator : AbstractValidator<GetUsersQuery>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="GetUsersQueryValidator"/> class.
    /// </summary>
    public GetUsersQueryValidator()
    {
        Include(new PagedSearchQueryValidationRules(minSearchTermLength: 1));

        RuleFor(x => x.OrderBy)
            .Must(UserCustomFieldExtensions.IsAllowedUserOrderBy)
            .WithLocalizedMessage(ErrorCodes.ValidationUsersOrderByInvalid, x => [x.OrderBy])
            .When(x => !string.IsNullOrWhiteSpace(x.OrderBy));
    }
}
