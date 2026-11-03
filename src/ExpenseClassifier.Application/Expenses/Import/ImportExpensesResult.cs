using ExpenseClassifier.Application.Abstractions.Import;
using ExpenseClassifier.Domain.Expenses;

namespace ExpenseClassifier.Application.Expenses.Import;

public sealed record ImportExpensesResult(
    int TotalRows,
    int ImportedCount,
    int FailedCount,
    int ClassifiedByAiCount,
    int UncategorizedCount,
    IReadOnlyList<ImportRowError> FailedRows,
    IReadOnlyList<ExpenseDto> Expenses)
{
    internal static ImportExpensesResult Create(int totalRows, IReadOnlyList<Expense> imported, IEnumerable<ImportRowError> failedRows)
    {
        var orderedFailures = failedRows.OrderBy(error => error.RowNumber).ToList();

        return new ImportExpensesResult(
            totalRows,
            imported.Count,
            orderedFailures.Count,
            imported.Count(expense => expense.ClassificationSource == ClassificationSource.Ai),
            imported.Count(expense => expense.Category.IsUncategorized),
            orderedFailures,
            [.. imported.Select(ExpenseDto.From)]);
    }
}
