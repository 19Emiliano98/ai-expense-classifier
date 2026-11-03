using ExpenseClassifier.Application.Common.Validation;

namespace ExpenseClassifier.Application.Expenses.Queries;

public sealed record GetExpensesQuery(
    int Page = GetExpensesQuery.DefaultPage,
    int PageSize = GetExpensesQuery.DefaultPageSize,
    string? Category = null,
    DateOnly? From = null,
    DateOnly? To = null)
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public ExpenseFilter ToFilter() => new(Category, From, To);

    internal void Validate() =>
        ToFilter()
            .Validate(new ValidationErrorCollector())
            .AddIf(Page < 1, nameof(Page), "'Page' must be greater than or equal to 1.")
            .AddIf(PageSize is < 1 or > MaxPageSize, nameof(PageSize), $"'PageSize' must be between 1 and {MaxPageSize}.")
            .ThrowIfAny();
}
