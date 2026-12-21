using FluentValidation;

namespace VyatStat.Kernel.Application.Pagination;

/// <summary>Validation rules shared by the paged queries.</summary>
public static class PagedQueryValidation
{
    /// <summary>Checks the page number and the page size.</summary>
    /// <typeparam name="TQuery">The query type.</typeparam>
    /// <param name="validator">The validator of the query; call this from its constructor.</param>
    public static void AddPagingRules<TQuery>(this AbstractValidator<TQuery> validator)
        where TQuery : IPagedQuery
    {
        ArgumentNullException.ThrowIfNull(validator);

        validator.RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1).WithErrorCode(PagingErrorCodes.PageOutOfRange);
        validator.RuleFor(query => query.PageSize)
            .InclusiveBetween(1, Paging.MaxPageSize).WithErrorCode(PagingErrorCodes.PageSizeOutOfRange);
    }
}
