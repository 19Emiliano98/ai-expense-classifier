using ExpenseClassifier.Web.Api.Models;

namespace ExpenseClassifier.Web.Api;

public interface IExpenseApiClient
{
    Task<ImportResult> ImportAsync(Stream content, string fileName, CancellationToken cancellationToken);

    Task<PagedResult<Expense>> GetExpensesAsync(ExpenseQuery query, CancellationToken cancellationToken);

    Task<ExpenseSummary> GetSummaryAsync(ExpenseFilter filter, CancellationToken cancellationToken);

    Task<IReadOnlyList<Category>> GetCategoriesAsync(CancellationToken cancellationToken);

    Task<Expense> UpdateCategoryAsync(Guid expenseId, string category, CancellationToken cancellationToken);

    Task<ExportedFile> ExportAsync(ExpenseFilter filter, CancellationToken cancellationToken);
}
