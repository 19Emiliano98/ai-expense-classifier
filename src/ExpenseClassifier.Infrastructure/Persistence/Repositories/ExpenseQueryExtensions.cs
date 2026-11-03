using ExpenseClassifier.Application.Expenses;
using ExpenseClassifier.Domain.Expenses;

namespace ExpenseClassifier.Infrastructure.Persistence.Repositories;

internal static class ExpenseQueryExtensions
{
    public static IQueryable<Expense> ApplyFilter(this IQueryable<Expense> query, ExpenseFilter filter)
    {
        if (filter.HasCategory)
        {
            var category = filter.Category!.Trim();
            query = query.Where(expense => expense.Category.Name == category);
        }

        if (filter.From is { } from)
        {
            query = query.Where(expense => expense.Date >= from);
        }

        if (filter.To is { } to)
        {
            query = query.Where(expense => expense.Date <= to);
        }

        return query;
    }
}
