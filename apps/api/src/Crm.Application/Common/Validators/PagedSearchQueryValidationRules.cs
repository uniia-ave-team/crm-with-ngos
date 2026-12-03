using Crm.Application.Common.Interfaces;
using Crm.Domain.Constants;
using Crm.Domain.Resources;
using FluentValidation;

namespace Crm.Application.Common.Validators;

/// <summary>
/// Provides validation rules for queries implementing <see cref="IPagedSearchQuery"/>.
/// </summary>
public sealed class PagedSearchQueryValidationRules : AbstractValidator<IPagedSearchQuery>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PagedSearchQueryValidationRules"/> class.
    /// </summary>
    /// <param name="minSearchTermLength">
    /// The minimum allowed length for a non-whitespace search term. Defaults to <see cref="SearchValidationConstants.MinSearchTermLength"/>.
    /// Pass <c>0</c> or <c>1</c> to allow short search terms.
    /// </param>
    public PagedSearchQueryValidationRules(int minSearchTermLength = SearchValidationConstants.MinSearchTermLength)
    {
        RuleFor(x => x.PageNumber)
            .GreaterThanOrEqualTo(PaginationConstants.MinPageNumber)
            .WithLocalizedMessage(ErrorCodes.ValidationPageNumberMin, PaginationConstants.MinPageNumber);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(PaginationConstants.MinPageSize, PaginationConstants.MaxPageSize)
            .WithLocalizedMessage(ErrorCodes.ValidationPageSizeRange, PaginationConstants.MinPageSize, PaginationConstants.MaxPageSize);

        RuleFor(x => x.OrderBy)
            .ApplyOptionalTextRules(
                SearchValidationConstants.MaxSearchTermLength,
                ErrorCodes.ValidationOrderByMaxLength)
            .When(x => !string.IsNullOrEmpty(x.OrderBy));

        RuleFor(x => x.SortOrder)
            .Must(IsValidSortOrder)
            .WithLocalizedMessage(ErrorCodes.ValidationSortOrderInvalid, SortOrderConstants.Ascending, SortOrderConstants.Descending)
            .When(x => !string.IsNullOrEmpty(x.SortOrder));

        RuleFor(x => x.SearchTerm)
            .ApplyOptionalTextRules(
                SearchValidationConstants.MaxSearchTermLength,
                ErrorCodes.ValidationSearchTermMaxLength)
            .When(x => x.SearchTerm is not null);

        if (minSearchTermLength > 1)
        {
            RuleFor(x => x.SearchTerm)
                .Must(term => term!.Trim().Length >= minSearchTermLength)
                .WithLocalizedMessage(ErrorCodes.ValidationSearchTermMinLength, minSearchTermLength)
                .When(x => !string.IsNullOrWhiteSpace(x.SearchTerm));
        }
    }

    private static bool IsValidSortOrder(string? sortOrder)
    {
        if (string.IsNullOrWhiteSpace(sortOrder))
        {
            return false;
        }

        string trimmed = sortOrder.Trim();
        return string.Equals(trimmed, SortOrderConstants.Ascending, StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmed, SortOrderConstants.Descending, StringComparison.OrdinalIgnoreCase);
    }
}
